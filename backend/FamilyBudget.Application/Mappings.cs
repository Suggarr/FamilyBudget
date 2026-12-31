using AutoMapper;
using FamilyBudget.Application.Dtos.Expenses;
using FamilyBudget.Application.Dtos.Families;
using FamilyBudget.Application.Dtos.Incomes;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application
{
    public class Mappings : Profile
    {
        public Mappings()
        {
            CreateMap<Expense, ExpenseDto>();
            CreateMap<Income, IncomeDto>()
                .ForCtorParam(nameof(IncomeDto.Source), options => options.MapFrom(income => income.Source));
            CreateMap<Family, FamilyDto>();
            CreateMap<User, FamilyMemberDto>();
            CreateMap<Receipt, ReceiptDto>();
            CreateMap<ReceiptItem, ReceiptItemDto>();
        }
    }
}
