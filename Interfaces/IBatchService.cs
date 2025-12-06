using System.Collections.Generic;
using System.Threading.Tasks;

public interface IBatchService
{
    Task CreateBatchAsync(Batch batch, List<string> codes);
}