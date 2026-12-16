using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class ServiceTests {
    readonly Mock<IUnitOfWork> unit = new();
    readonly Mock<IRepository<Employee>> staff = new();
    readonly Mock<ITicketRepository> tickets = new();
    readonly Employee author = new() { Name = "Иван Петров" };
    public ServiceTests() {
        unit.SetupGet(x => x.Employees).Returns(staff.Object);
        unit.SetupGet(x => x.Tickets).Returns(tickets.Object);
        staff.Setup(x => x.AddAsync(author)).Returns(Task.CompletedTask);
        tickets.Setup(x => x.AddAsync(It.IsAny<Ticket>()))
            .Callback<Ticket>(t => t.Id = 7).Returns(Task.CompletedTask);
    }

    [Fact, Trait("Stage", "Baseline")]
    public async Task RegisterTrimsTitle() {
        unit.Setup(x => x.CommitAsync()).ReturnsAsync(2);
        int id = await new TicketService(unit.Object).Register(author, "  Принтер  ");
        Assert.Equal(7, id);
        staff.Verify(x => x.AddAsync(author), Times.Once);
        tickets.Verify(x => x.AddAsync(It.Is<Ticket>(t =>
            t.Title == "Принтер" && t.Employee == author && t.Status == "Новая")),
            Times.Once);
        unit.Verify(x => x.CommitAsync(), Times.Once);
    }

    [Theory, InlineData(null), InlineData(""), InlineData("  ")]
    public async Task RejectEmpty(string? title) {
        var service = new TicketService(unit.Object);
        await Assert.ThrowsAsync<ArgumentException>(() => service.Register(author, title!));
        unit.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveErrorPreservesCause() {
        var cause = new DbUpdateException("test");
        unit.Setup(x => x.CommitAsync()).ThrowsAsync(cause);
        var service = new TicketService(unit.Object);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.Register(author, "ПК"));
        Assert.Same(cause, error.InnerException);
        unit.Verify(x => x.CommitAsync(), Times.Once);
    }
}

public class RepositoryTests {
    [Fact]
    public async Task AsyncCycle() {
        await using var db = new DeskDb();
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var u = new UnitOfWork(db);
        var employee = new Employee { Name = "Иван Петров" };
        int id = await new TicketService(u).Register(employee, "Не печатает принтер");
        db.ChangeTracker.Clear();
        Assert.Equal(employee.Name, (await db.Employees.SingleAsync()).Name);
        Assert.Equal(employee.Id, (await db.Tickets.SingleAsync()).EmployeeId);
        db.ChangeTracker.Clear();
        var ticket = Assert.Single(await u.Tickets.ByEmployee(employee.Id));
        Assert.Equal(id, ticket.Id);
        Assert.Equal(employee.Id, ticket.EmployeeId);
        Assert.Equal("Новая", ticket.Status);
        Assert.Empty(await u.Tickets.ByEmployee(-1));
        ticket.Status = "В работе";
        await u.Tickets.UpdateAsync(ticket);
        await u.CommitAsync();
        db.ChangeTracker.Clear();
        Assert.Equal("В работе", (await u.Tickets.GetByIdAsync(id))!.Status);
        await u.Tickets.DeleteAsync(id);
        await u.CommitAsync();
        db.ChangeTracker.Clear();
        await u.Tickets.DeleteAsync(id);
        Assert.Equal(0, await u.CommitAsync());
        Assert.Empty(await u.Tickets.GetAllAsync());
        Assert.Single(u.Employees.GetAll());
    }

    [Fact]
    public async Task SyncCycle() {
        await using var db = new DeskDb();
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var repo = new GenericRepository<Employee>(db);
        var e = new Employee { Name = "Анна" };
        repo.Add(e);
        db.SaveChanges();
        e.Name = "Нина";
        repo.Update(e);
        db.SaveChanges();
        db.ChangeTracker.Clear();
        Assert.Equal("Нина", repo.GetById(e.Id)!.Name);
        repo.Delete(e.Id);
        db.SaveChanges();
        repo.Delete(e.Id);
        Assert.Equal(0, db.SaveChanges());
        Assert.Empty(repo.GetAll());
    }
}

