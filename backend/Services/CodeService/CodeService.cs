using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Gorinich.Services.CodeService
{
    public class CodeService : ICodeService
    {
        private readonly AppDBContext _context;

        public CodeService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<Guid> CreateCode(Guid currentUser, CancellationToken ct = default)
        {
            var userExists = await _context.Users.AnyAsync(u => u.Id == currentUser, ct);
            if (!userExists)
            {
                throw new NotFoundException($"Пользователь с Id {currentUser} не найден.");
            }

            string generatedCode;
            bool codeExists;
            do
            {
                generatedCode = GenerateRandomCode();
                codeExists = await _context.TesterCodes.AnyAsync(c => c.Code == generatedCode, ct);
            }
            while (codeExists);

            var testerCode = new TesterCode
            {
                Id = Guid.NewGuid(),
                Code = generatedCode,
                Status = CodeStatus.PANNDING,
                UserId = currentUser
            };

            await _context.TesterCodes.AddAsync(testerCode, ct);
            await _context.SaveChangesAsync(ct);

            return testerCode.Id;
        }

        private static string GenerateRandomCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; 

            return $"TSU-{RandomNumberGenerator.GetString(chars, 4)}-{RandomNumberGenerator.GetString(chars, 4)}";

        }

        public async Task<List<TesterCodeDTO>> GetAllCode(CancellationToken ct = default)
        {
            return await _context.TesterCodes
                .AsNoTracking()
                .OrderBy(c => c.Status == CodeStatus.USED)
                .Select(c => new TesterCodeDTO
                {
                    Id = c.Id,
                    Code = c.Code,
                    Status = c.Status
                })
                .ToListAsync(ct);
        }

        public async Task DeleteCode(Guid codeId, CancellationToken ct = default)
        {
            var code = await _context.TesterCodes.FirstOrDefaultAsync(c => c.Id == codeId, ct);

            if (code == null)
            {
                throw new NotFoundException($"Код с Id {codeId} не найден.");
            }

            _context.TesterCodes.Remove(code);

            await _context.SaveChangesAsync(ct);
        }

        public async Task UseCode(Guid userId, CodeRequest codeRequest, CancellationToken ct = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user == null)
            {
                throw new NotFoundException($"Пользователь с Id {userId} не найден");
            }

            if (user.Role == UserRole.TESTER)
            {
                throw new BadRequestException("Пользователь уже имеет роль тестировщика");
            }

            if (user.Status == UserStatus.WaitTesterAllow)
            {
                throw new BadRequestException("Пользователь уже отправил заявку и ожидает подтверждения");
            }

            var code = await _context.TesterCodes.FirstOrDefaultAsync(c => c.Code == codeRequest.Code, ct);
            if (code == null)
            {
                throw new NotFoundException($"Код с Id {codeRequest.Code} не найден");
            }

            if (code.Status == CodeStatus.USED)
            {
                throw new BadRequestException("Данный код уже был использован");
            }

            user.Status = UserStatus.WaitTesterAllow;
            code.Status = CodeStatus.USED;

            await _context.SaveChangesAsync(ct);
        }

    }
}