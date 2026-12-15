using AutoMapper;
using FamilyBudget.Application.Dtos.Expenses;
using FamilyBudget.Application.Dtos.Families;
using FamilyBudget.Application.Dtos.Incomes;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application
{
    public class Mappings : Profile
    {
        public Mappings()
        {
            CreateMap<Expense, ExpenseDto>();
            CreateMap<Income, IncomeDto>()
                .ForCtorParam(nameof(IncomeDto.Description), options => options.MapFrom(income => income.Source));
            CreateMap<Family, FamilyDto>();
            CreateMap<User, FamilyMemberDto>();
        }
    }
}
