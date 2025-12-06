using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Azure.Cosmos;
using EclQrCodeManagerAPI.Entities;
using EclQrCodeManagerAPI.Interfaces;

// Alias to avoid ambiguity with Microsoft.Azure.Cosmos.User
using UserEntity = EclQrCodeManagerAPI.Entities.User;

namespace EclQrCodeManagerAPI.Data
{
    public class CosmosUserRepository : IComosRepository
    {
        private readonly Container _container;

        public CosmosUserRepository(Container container)
        {
            _container = container;
        }

        public async Task<IEnumerable<UserEntity>> GetAllAsync()
        {
            var query = _container.GetItemQueryIterator<UserEntity>(new QueryDefinition("SELECT * FROM c"));
            var results = new List<UserEntity>();
            while (query.HasMoreResults)
            {
                var resp = await query.ReadNextAsync().ConfigureAwait(false);
                results.AddRange(resp.Resource);
            }
            return results;
        }

        public async Task<UserEntity?> GetByUserIdAsync(string userId)
        {
            var sql = "SELECT * FROM c WHERE c.UserID = @userId";
            var qd = new QueryDefinition(sql).WithParameter("@userId", userId);
            var requestOptions = new QueryRequestOptions { PartitionKey = new PartitionKey(userId), MaxItemCount = 1 };
            var it = _container.GetItemQueryIterator<UserEntity>(qd, requestOptions: requestOptions);
            if (it.HasMoreResults)
            {
                var resp = await it.ReadNextAsync().ConfigureAwait(false);
                return resp.Resource.FirstOrDefault();
            }
            return null;
        }

        public async Task<UserEntity?> GetByNumericIdAsync(int numericId)
        {
            // If you don't know the partition key for the id, we must query (cross-partition) by id string.
            var idString = numericId.ToString();
            var sql = "SELECT * FROM c WHERE c.id = @id";
            var qd = new QueryDefinition(sql).WithParameter("@id", idString);
            var it = _container.GetItemQueryIterator<UserEntity>(qd, requestOptions: new QueryRequestOptions { MaxItemCount = 1 });
            if (it.HasMoreResults)
            {
                var resp = await it.ReadNextAsync().ConfigureAwait(false);
                return resp.Resource.FirstOrDefault();
            }
            return null;
        }
    }
}