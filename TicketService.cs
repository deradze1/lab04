public class TicketService {
    readonly IUnitOfWork unit;
    public TicketService(IUnitOfWork u) { unit = u; }
    public async Task<int> Register(Employee author, string title) {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Нет темы");
        var item = new Ticket { Title = title.Trim(), Employee = author };
        await unit.Employees.AddAsync(author);
        await unit.Tickets.AddAsync(item);
        try {
            await unit.CommitAsync();
        } catch (Microsoft.EntityFrameworkCore.DbUpdateException ex) {
            throw new InvalidOperationException("Ошибка сохранения заявки", ex);
        }
        return item.Id;
    }
}
