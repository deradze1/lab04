using Microsoft.EntityFrameworkCore;

public class Employee {
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
public class Ticket {
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "Новая";
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
public class DeskDb : DbContext {
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    protected override void OnConfiguring(DbContextOptionsBuilder b) =>
        b.UseSqlite("Data Source=:memory:;Foreign Keys=True");
}

public interface IRepository<T> where T : class {
    T? GetById(int id);
    IEnumerable<T> GetAll();
    void Add(T entity);
    void Update(T entity);
    void Delete(int id);
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
}
public interface ITicketRepository : IRepository<Ticket> {
    Task<List<Ticket>> ByEmployee(int employeeId);
}
public class GenericRepository<T> : IRepository<T> where T : class {
    protected readonly DbSet<T> rows;
    public GenericRepository(DeskDb db) { rows = db.Set<T>(); }
    public T? GetById(int id) => rows.Find(id);
    public IEnumerable<T> GetAll() => rows.ToList();
    public void Add(T entity) => rows.Add(entity);
    public void Update(T entity) => rows.Update(entity);
    public void Delete(int id) {
        if (GetById(id) is T entity) rows.Remove(entity);
    }
    public Task<T?> GetByIdAsync(int id) => rows.FindAsync(id).AsTask();
    public Task<List<T>> GetAllAsync() => rows.ToListAsync();
    public async Task AddAsync(T entity) { await rows.AddAsync(entity); }
    public Task UpdateAsync(T entity) {
        Update(entity);
        return Task.CompletedTask;
    }
    public async Task DeleteAsync(int id) {
        if (await GetByIdAsync(id) is T entity) rows.Remove(entity);
    }
}
public class TicketRepository : GenericRepository<Ticket>, ITicketRepository {
    public TicketRepository(DeskDb db) : base(db) {}
    public Task<List<Ticket>> ByEmployee(int employeeId) =>
        rows.Where(t => t.EmployeeId == employeeId).ToListAsync();
}
public interface IUnitOfWork {
    IRepository<Employee> Employees { get; }
    ITicketRepository Tickets { get; }
    Task<int> CommitAsync();
}
public class UnitOfWork : IUnitOfWork {
    readonly DeskDb db;
    public IRepository<Employee> Employees { get; }
    public ITicketRepository Tickets { get; }
    public UnitOfWork(DeskDb context) {
        db = context;
        Employees = new GenericRepository<Employee>(db);
        Tickets = new TicketRepository(db);
    }
    public Task<int> CommitAsync() => db.SaveChangesAsync();
}
