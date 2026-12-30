using FamilyBudget.Core.Interfaces;
using FamilyBudget.Persistence.Mapper;
using FamilyBudget.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FamilyBudget.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FamilyBudgetDbContext");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Required configuration \"ConnectionStrings:FamilyBudgetDbContext\" is missing or empty.");
        }
        
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddAutoMapper(typeof(UserMappingProfile).Assembly);

        services.AddScoped<IFamilyRepository, FamilyRepository>();
        services.AddScoped<IFamilyInviteRepository, FamilyInviteRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<IIncomeRepository, IncomeRepository>();
        services.AddScoped<IGoalRepository, GoalRepository>();
        services.AddScoped<ISavingsContributionRepository, SavingsContributionRepository>();
        services.AddScoped<ISavingsWithdrawalRepository, SavingsWithdrawalRepository>();
        services.AddScoped<IReceiptJobRepository, ReceiptJobRepository>();
        services.AddScoped<IReceiptRepository, ReceiptRepository>();
        services.AddScoped<IReportSubscriptionRepository, ReportSubscriptionRepository>();
        services.AddScoped<IFinanceWriter, FinanceWriter>();
        services.AddScoped<IFamilyMembershipWriter, FamilyMembershipWriter>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        services.AddScoped<IAccountRegistrationWriter, AccountRegistrationWriter>();

        return services;
    }
}
