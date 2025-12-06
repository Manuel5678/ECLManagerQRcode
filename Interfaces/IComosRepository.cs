using System.Collections.Generic;
using System.Threading.Tasks;
using EclQrCodeManagerAPI.Entities;

namespace EclQrCodeManagerAPI.Interfaces
{
    // Public interface so DI and controllers can consume it
    public interface IComosRepository
    {
        Task<IEnumerable<User>> GetAllAsync();
        Task<User?> GetByUserIdAsync(string userId);
        Task<User?> GetByNumericIdAsync(int numericId);
    }
}
