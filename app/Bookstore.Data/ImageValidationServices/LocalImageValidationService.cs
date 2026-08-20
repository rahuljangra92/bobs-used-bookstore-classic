using Bookstore.Domain;
using System.IO;
using System.Threading.Tasks;

namespace Bookstore.Data.ImageValidationServices
{
    public class LocalImageValidationService : IImageValidationService
    {
        public Task<bool> IsSafeAsync(Stream? image)
        {
            return Task.FromResult(true);
        }
    }
}
