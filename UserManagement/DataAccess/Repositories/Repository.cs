using DataAccess.Models;

namespace DataAccess.Repositories
{
    public abstract class Repository<T> where T : BaseEntity
    {
        protected readonly List<T> _items = new();

        public T? GetById(Guid id) => _items.FirstOrDefault(item => item.Id == id);

        public void Delete(T item) => _items.RemoveAll(i => i.Id == item.Id);

        public List<T> GetAll() => _items.ToList();
    }
}
