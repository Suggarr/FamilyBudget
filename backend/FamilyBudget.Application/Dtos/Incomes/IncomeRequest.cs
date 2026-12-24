using System.ComponentModel.DataAnnotations;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Dtos.Incomes
{
    public sealed class IncomeRequest
    {
        public required decimal Amount { get; init; }
        public required DateTimeOffset Date { get; init; }
        [Required]
        [MaxLength(Income.MAX_SOURCE_LENGTH)]
        public required string Source { get; init; }
    }
}
