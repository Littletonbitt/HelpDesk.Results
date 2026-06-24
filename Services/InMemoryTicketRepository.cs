using HelpDesk.Results.Models;

namespace HelpDesk.Results.Services;

public class InMemoryTicketRepository: ITicketRepository
{
	private readonly List<Ticket> _tickets;
	private int _nextId;
	
	public InMemoryTicketRepository()
	{
		_tickets = new List<Ticket>
		{
			new Ticket(1, "the first ticket", "resolved", 3, DateTime.UtcNow.AddHours(-2)),
			new Ticket(2, "the second ticket", "pending", 1, DateTime.UtcNow.AddHours(-1)),
			new Ticket(3, "the third ticket", "new", 2, DateTime.UtcNow.AddMinutes(-30))
		};

		_nextId = _tickets.Max(t => t.Id) + 1;
	}
	public IEnumerable<Ticket> GetAll() => _tickets;

	public Ticket? GetById(int id) => _tickets.FirstOrDefault(t => t.Id == id);

	public Ticket Create(string title, int priority)
	{
		var newTicket = new Ticket(
			Id: _nextId++,
            		Title: title,
            		Status: "New",
            		Priority: priority,
            		CreatedAt: DateTime.UtcNow		
		);
		_tickets.Add(newTicket);
        	return newTicket;
	}
}
