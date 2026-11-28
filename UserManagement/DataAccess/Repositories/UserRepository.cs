using DataAccess.Models;

namespace DataAccess.Repositories
{
    public class UserRepository : Repository<BaseEntity>
    {
        public BaseEntity? GetByUsername(string username) =>
            _items.FirstOrDefault(item => string.Equals(item.Username, username, StringComparison.OrdinalIgnoreCase));

        public bool TryAdd(BaseEntity user)
        {
            if (string.IsNullOrWhiteSpace(user.Username) || GetByUsername(user.Username) is not null)
                return false;

            _items.Add(user);
            return true;
        }
    }
}
