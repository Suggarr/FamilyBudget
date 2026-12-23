using AutoMapper;
using FamilyBudget.Core.Models.Auth;
using FamilyBudget.Persistence.Entities;


namespace FamilyBudget.Persistence.Mapper
{
    public class TokenMappingProfile : Profile
    {
        public TokenMappingProfile()
        {
            CreateMap<RefreshTokenEntity, RefreshToken>().ConstructUsing(t => RefreshToken.Restore(t.Id, t.AccountId, t.TokenHash, t.CreatedAtUtc, t.ExpiresAtUtc, t.UsedAtUtc, t.RevokedAtUtc, t.ReplacedByTokenId).Value);

            CreateMap<RefreshToken, RefreshTokenEntity>()
                .ForMember(e => e.Account, o => o.Ignore())
                .ForMember(e => e.ReplacedByToken, o => o.Ignore()); 
        }
        
    }
}
