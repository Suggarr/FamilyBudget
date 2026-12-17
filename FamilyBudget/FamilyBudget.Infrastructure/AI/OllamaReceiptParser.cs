using System.Text.Json;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OllamaSharp.Models;

namespace FamilyBudget.Infrastructure.AI;

public sealed class OllamaReceiptParser : IReceiptParser
{
    private const string SystemPrompt = """
        Ты точный помощник по распознаванию кассовых чеков.
        Извлекай только информацию, которая видна на переданном изображении чека.
        Для каждой позиции извлеки название, количество, цену за единицу, скидку и итоговую сумму позиции.
        Количество может быть десятичным числом, например вес в килограммах: 0.550 или 1.105.
        Извлеки магазин, дату покупки, сумму до скидки, скидку, налог при наличии и итоговую сумму чека.
        Итоговая сумма — фактически уплаченная сумма после скидок.
        Внимательно читай каждую цифру: не округляй и не приближай значения.
        Например, если на чеке указано 1.105, верни именно 1.105, а не 1.1 или 1.2.
        Если данные позиции различимы, проверь, что quantity * unitPrice с учётом скидки соответствует totalAmount.
        Не придумывай товары, магазин, даты, цены, скидки или налоги.
        Для отсутствующей строки возвращай null, для неизвестного числового значения — 0, а нечитаемые позиции не включай в список.

        ДАТА ПОКУПКИ (purchasedAt): найди дату и время продажи, а не срок действия акции или карты.
        В ДД.ММ.ГГГГ, ДД-ММ-ГГГГ и ДД.ММ.ГГ первая группа — день, вторая — месяц, последняя — год.
        Переставляй только целые группы. Не склеивай день и месяц в год. Для ГГГГ-ММ-ДД сохрани порядок.
        Верни строку ГГГГ-ММ-ДДTчч:мм:сс. Сохрани время с чека; если секунды не напечатаны, поставь 00.
        Примеры формата: «23.04.2025 09:17:35» → «2025-04-23T09:17:35», «07.11.24 14:08» → «2024-11-07T14:08:00».
        Сверь день, месяц и год с чеком. Если дата не видна, неоднозначна или невозможна, верни null.

        ФОРМАТ ЧИСЕЛ: чек может использовать точку или запятую как десятичный разделитель.
        Сначала определи формат по значениям на чеке, затем всегда возвращай числа в JSON с точкой как десятичным разделителем.
        Например: 7499.00, а не 7.499,00 или 7,499.00.

        ВАЛЮТА: приложение ведёт расходы в белорусских рублях. Всегда указывай currency как BYN.
        Сохраняй названия товаров на языке, напечатанном в чеке.
        """;

    private const string UserPrompt = "Распознай чек и верни данные строго в запрошенной JSON-структуре.";
    private const string ItemOperandOrderPrompt = """
        ПОРЯДОК ЦЕНЫ И КОЛИЧЕСТВА В ЧЕКАХ РАЗЛИЧАЕТСЯ.
        Не считай первое число автоматически количеством, а второе ценой.
        Сначала определи шаблон всего чека по заголовкам столбцов и нескольким хорошо
        читаемым позициям, затем применяй этот шаблон ко всем позициям.

        Возможны оба варианта:
        - «1,853 X 286,00 = 529,96» может означать
          quantity=1.853, unitPrice=286.00, totalAmount=529.96;
        - «5,69 * 1,395 = 7,94» может означать
          unitPrice=5.69, quantity=1.395, totalAmount=7.94.

        Используй позиции с множителем 1.000 для определения шаблона:
        в строке «1,28 * 1,000 = 1,28» число 1.000 является количеством,
        а 1.28 — ценой за единицу. Для весового товара сохраняй количество
        полностью, со всеми видимыми тремя знаками: 1.395, 1.142 или 0.298.
        Не меняй местами quantity и unitPrice после того, как определил шаблон чека.

        Каждая отдельно напечатанная строка или блок товара является отдельной
        позицией items. Если одинаковый товар напечатан два раза подряд с одинаковым
        кодом, названием и ценой, верни две позиции и не объединяй их.
        Строку «ТОВАРОВ В ЧЕКЕ» используй как дополнительную проверку полноты,
        включая отдельно напечатанную техническую позицию «Социальная скидка».
        Не придумывай нечитаемые товары для достижения указанного количества.

        Пример повторяющегося товара:
        «Мука; 1,28 * 1,000 = 1,28; СКИДКА = -0,13;
        Мука; 1,28 * 1,000 = 1,28; СКИДКА = -0,13»
        означает две отдельные позиции items с одинаковым названием.
        """;
    private const string DiscountSignPrompt = """
        Денежные значения скидок в JSON всегда должны быть неотрицательными.
        Если на чеке напечатано «СКИДКА -0,01», верни item.discountAmount=0.01.
        Строка «СКИДКА» не является отдельным товаром и не должна попадать в items.

        Читай позиции строго сверху вниз блоками. Числовая строка вида «цена x количество = сумма»
        относится к ближайшему ПРЕДЫДУЩЕМУ названию товара, а не к следующему названию.
        Строка «СКИДКА» внутри такого блока относится к этому же предыдущему товару и не может
        быть перенесена на соседнюю позицию. Не начинай новую позицию по строке скидки.
        Если после товара до начала следующего товарного блока нет строки «СКИДКА»,
        то item.discountAmount этого товара равен 0. Не заимствуй скидку у следующего товара.

        Пример последовательности:
        «Напиток; 3,19 * 1,000 = 3,19;
        Творог; 2,32 * 1,000 = 2,32; СКИДКА НА СУММУ = -0,23»
        означает, что у напитка discountAmount=0, а у творога discountAmount=0.23.

        Отдельно найди итоговую скидку во всём чеке: её метки могут быть «ИТОГО СКИДКА»,
        «СКИДКА ИТОГО», «ОБЩАЯ СКИДКА», «ВАША СКИДКА» или просто «СКИДКА» в блоке итогов.
        Она может находиться после строк «ИТОГО» или «ИТОГО К ОПЛАТЕ».
        Это discountAmount всего чека, а не скидка товара. Если итоговой строки нет,
        discountAmount всего чека равен сумме item.discountAmount всех позиций.

        НДС И ОКРУГЛЕНИЕ НЕ ЯВЛЯЮТСЯ СКИДКОЙ:
        - строки «НДС 10%», «НДС 20%», «СУММА НДС», «СУММА НДС 10%»,
          «СУММА НДС 20%», «НАЛОГ» содержат информацию о налоге;
        - процент НДС возле товара не является процентом скидки;
        - значения из строк НДС запрещено записывать в item.discountAmount
          или discountAmount всего чека;
        - строка «ОКРУГЛЕНИЕ» является отдельной корректировкой итоговой суммы,
          а не скидкой товара или всего чека;
        - не создавай отдельные позиции для НДС, налога или округления.

        ТЕХНИЧЕСКУЮ СТРОКУ СОЦИАЛЬНОЙ СКИДКИ СОХРАНЯЙ КАК ПОЗИЦИЮ:
        - строка вида «Социальная скидка 10%; 0,00 * 1,000 = 0,00»
          должна попадать в items отдельной позицией с quantity=1.000,
          unitPrice=0, item.discountAmount=0 и item.totalAmount=0;
        - не заменяй нулевое значение этой позиции общей скидкой чека;
        - денежную сумму скидки всего чека бери из итоговых строк «СКИДКА»,
          «ВАШИ СКИДКИ» или «ИТОГО СКИДКА»;
        - пример «ИТОГО 35,69; ИТОГО СКИДКА -2,84; ИТОГО К ОПЛАТЕ 32,85»
          означает subtotal=35.69, discountAmount=2.84, totalAmount=32.85.
        """;
    private const string TotalsAndItemsPrompt = """
        Обязательно различай промежуточную сумму и сумму к оплате:
        - надписи «ИТОГ», «К ОПЛАТЕ» и «ОПЛАЧЕНО» означают totalAmount — фактически уплаченную сумму;
        - надписи «ВСЕГО» и «СУММА» перед общей скидкой означают subtotal — сумму до общей скидки;
        - строка «СКИДКА» непосредственно перед итогом означает discountAmount всего чека;
        - скидка, напечатанная внутри блока товара, относится только к этому товару и записывается в item.discountAmount;
        - сумма строк товаров может совпадать с subtotal, а не с totalAmount, если ниже указана дополнительная скидка на весь чек.

        Пример: «ВСЕГО 546,52; СКИДКА 27,33; ИТОГ 519,19» означает
        subtotal=546.52, discountAmount=27.33, totalAmount=519.19.

        Пример с построчными скидками: «ИТОГО 34,80; ИТОГО К ОПЛАТЕ 34,73;
        ИТОГО СКИДКА -0,07» означает subtotal=34.80, discountAmount=0.07,
        totalAmount=34.73. Не возвращай discountAmount=0, если на чеке видна
        итоговая скидка или скидки позиций.

        Пример с НДС и округлением: «ПОДЫТОГ 1016,21; ОКРУГЛЕНИЕ 0,21;
        ИТОГ 1016,00; СУММА НДС 20% 78,66; СУММА НДС 10% 59,48» означает
        subtotal=1016.21, discountAmount=0, totalAmount=1016.00,
        taxAmount=138.14. Числа 78.66 и 59.48 являются частями НДС,
        а не скидками. Число 0.21 является округлением, а не скидкой.

        Для каждой позиции всегда извлекай quantity и unitPrice из строки с умножением,
        предварительно определив их порядок по шаблону этого чека.
        Сохраняй дробное количество без округления.
        Если «2,000 X 9,20» сопровождается скидкой 1,84 и суммой 16,56, верни
        quantity=2.000, unitPrice=9.20, discountAmount=1.84, totalAmount=16.56.
        В качестве merchantName используй видимое название в верхней части чека, даже если там написано просто «Магазин».

        Перед ответом проверь арифметику:
        quantity * unitPrice - item.discountAmount приблизительно равно item.totalAmount,
        subtotal - discountAmount приблизительно равно totalAmount с учётом отдельно
        напечатанного округления. taxAmount является информационным значением уже включённого
        в стоимость налога: не прибавляй его к subtotal или totalAmount.
        Возвращай только JSON без пояснений.
        """;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IChatClient _chatClient;

    public OllamaReceiptParser(IChatClient chatClient)
    {
        _chatClient = chatClient;
    }

    public async Task<ReceiptParseResult> ParseAsync(
        byte[] imageBytes,
        string mediaType,
        CancellationToken cancellationToken = default)
    {
        if (imageBytes.Length == 0)
            throw new InvalidOperationException("Receipt image is empty.");

        var messages = new[]
        {
            new ChatMessage(ChatRole.System, SystemPrompt),
            new ChatMessage(ChatRole.User, new List<AIContent>
            {
                new TextContent(
                    $"{UserPrompt}\n\n{ItemOperandOrderPrompt}\n\n{TotalsAndItemsPrompt}\n\n{DiscountSignPrompt}"),
                new DataContent(imageBytes, mediaType)
            })
        };

        var chatOptions = new ChatOptions
        {
            Temperature = 0,
            MaxOutputTokens = 1024*3,
            ResponseFormat = ChatResponseFormat.ForJsonSchema<ReceiptParsePayload>(JsonOptions, "receipt")
        };
        chatOptions.AddOllamaOption(OllamaOption.Think, false);

        var response = await _chatClient.GetResponseAsync(messages, chatOptions, cancellationToken);

        if (string.IsNullOrWhiteSpace(response.Text))
            throw new InvalidOperationException("Ollama returned an empty receipt response.");

        var parsed = JsonSerializer.Deserialize<ReceiptParsePayload>(response.Text, JsonOptions)
            ?? throw new InvalidOperationException("Ollama returned invalid receipt JSON.");

        var items = parsed.Items?
            .Where(item => !string.IsNullOrWhiteSpace(item.Name) && !IsDiscountLine(item))
            .Select(item => new ReceiptParseItem(
                item.Name!.Trim(),
                item.Quantity > 0 ? item.Quantity : 1,
                item.UnitPrice,
                Math.Abs(item.DiscountAmount),
                item.TotalAmount))
            .ToList() ?? [];

        var itemDiscountAmount = items.Sum(item => item.DiscountAmount);
        var receiptDiscountAmount = ResolveReceiptDiscountAmount(parsed.DiscountAmount, itemDiscountAmount);
        var subtotal = parsed.Subtotal > 0
            ? parsed.Subtotal
            : items.Sum(item => item.TotalAmount);
        var totalAmount = ResolveTotalAmount(parsed, items, subtotal, receiptDiscountAmount);
        if (totalAmount <= 0)
            throw new InvalidOperationException("Ollama could not extract a positive receipt total.");

        return new ReceiptParseResult(
            parsed.MerchantName,
            parsed.PurchasedAt?.ToUniversalTime() ?? DateTime.UtcNow,
            subtotal,
            receiptDiscountAmount,
            parsed.TaxAmount,
            totalAmount,
            "BYN",
            items,
            response.Text);
    }

    private static decimal ResolveTotalAmount(
        ReceiptParsePayload parsed,
        IReadOnlyCollection<ReceiptParseItem> items,
        decimal subtotal,
        decimal receiptDiscountAmount)
    {
        if (parsed.TotalAmount > 0)
            return parsed.TotalAmount;

        var calculatedTotal = subtotal - receiptDiscountAmount + parsed.TaxAmount;

        return calculatedTotal > 0 ? calculatedTotal : items.Sum(item => item.TotalAmount);
    }

    private static decimal ResolveReceiptDiscountAmount(decimal parsedDiscountAmount, decimal itemDiscountAmount)
    {
        var extractedDiscount = Math.Abs(parsedDiscountAmount);
        if (extractedDiscount > 0)
            return extractedDiscount;

        return itemDiscountAmount;
    }

    private static bool IsDiscountLine(ReceiptParsePayloadItem item)
    {
        var name = item.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var isSocialDiscountPosition =
            name.Contains("социальн", StringComparison.OrdinalIgnoreCase) &&
            name.Contains("скидк", StringComparison.OrdinalIgnoreCase);

        return !isSocialDiscountPosition &&
               name.Contains("скидк", StringComparison.OrdinalIgnoreCase) &&
               item.TotalAmount <= 0;
    }

    private sealed class ReceiptParsePayload
    {
        public string? MerchantName { get; set; }
        public DateTime? PurchasedAt { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string? Currency { get; set; }
        public List<ReceiptParsePayloadItem>? Items { get; set; }
    }

    private sealed class ReceiptParsePayloadItem
    {
        public string? Name { get; set; }
        public decimal Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
