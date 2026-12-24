using AutoMapper;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Families;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Services
{
    public class FamilyService : IFamilyService
    {
        private readonly IFamilyRepository _familyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFamilyMembershipWriter _familyMembershipWriter;
        private readonly IMapper _mapper;

        public FamilyService(IFamilyRepository familyRepository,
            IUserRepository userRepository,
            IFamilyMembershipWriter familyMembershipWriter,
            IMapper mapper)
        {
            _familyRepository = familyRepository;
            _userRepository = userRepository;
            _familyMembershipWriter = familyMembershipWriter;
            _mapper = mapper;
        }

        public async Task<Result<Guid, CreateFamilyError>> CreateAsync(
            string name,
            Guid accountId,
            CancellationToken ct = default)
        {
            var user = await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return Result.Failure<Guid, CreateFamilyError>(CreateFamilyError.UserNotFound);
            }

            if (user.FamilyId is not null)
            {
                return Result.Failure<Guid, CreateFamilyError>(CreateFamilyError.UserAlreadyInFamily);
            }
            
            var familyResult = Family.Create(Guid.NewGuid(),  name);

            if (familyResult.IsFailure)
            {
                return Result.Failure<Guid, CreateFamilyError>(CreateFamilyError.InvalidFamilyName);
            }

            var family = familyResult.Value;
            
            var created = await _familyMembershipWriter.TryCreateFamilyAsync(family, accountId, ct);
            
            return created ? 
                Result.Success<Guid, CreateFamilyError>(family.Id) : 
                Result.Failure<Guid, CreateFamilyError>(CreateFamilyError.MembershipConflict);
        }

        public async Task<FamilyDto?> GetByIdAsync(Guid id)
        {
            var family = await _familyRepository.GetByIdAsync(id);
            return family is null ? null : _mapper.Map<FamilyDto>(family);
        }

        public async Task<FamilyDto?> GetByAccountIdAsync(Guid accountId,
            CancellationToken ct = default)
        {
            var family = await _familyRepository.GetByAccountIdAsync(accountId, ct);
            return family is null ? null : _mapper.Map<FamilyDto>(family);
        }

        public async Task<List<FamilyMemberDto>?> GetActiveByAccountIdAsync(Guid accountId, CancellationToken ct = default)
        {
            var family = await _familyRepository.GetByAccountIdAsync(accountId, ct);
            if (family is null)
            {
                return null;
            }
            
            var users = await _userRepository.GetActiveByFamilyIdAsync(family.Id, ct);

            return _mapper.Map<List<FamilyMemberDto>>(users);
        }
        
        public async Task<List<FamilyDto>> GetAllAsync()
        {
            var families = await _familyRepository.GetAllAsync();
            return _mapper.Map<List<FamilyDto>>(families);
        }

        public async Task DeleteAsync(Guid id)
        {
            await _familyRepository.DeleteAsync(id);
        }
    }
}
