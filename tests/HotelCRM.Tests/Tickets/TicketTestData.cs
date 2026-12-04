using HotelCRM.BLL.Factories;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Tests.Tickets;

/// <summary>Fixed values and small builders shared by the ticket tests (TC1-01 … TC1-10).</summary>
internal static class TicketTestData
{
    /// <summary>The fixed "now" of the ticket tests: 20/11/2026 08:00 (<c>10-kiem-thu.md</c> TC1-01, TC1-06).</summary>
    public static readonly DateTime Now = new(2026, 11, 20, 8, 0, 0);

    public const int TicketId = 12;
    public const int CustomerId = 5;
    public const int ManagerId = 2;
    public const int AnId = 4;
    public const int BinhId = 5;
    public const int MaxActive = 5;
    public const int ReopenDays = 7;

    /// <summary>Q3 tier figures (<c>04-quy-tac.md</c>): SLA factor and priority boost.</summary>
    public static readonly CustomerSlaProfile Standard = new(SlaFactor: 1.0, PriorityBoost: 0);
    public static readonly CustomerSlaProfile Silver = new(SlaFactor: 0.9, PriorityBoost: 0);
    public static readonly CustomerSlaProfile Gold = new(SlaFactor: 0.75, PriorityBoost: 1);
    public static readonly CustomerSlaProfile Vip = new(SlaFactor: 0.5, PriorityBoost: 2);

    /// <summary>The factory table as <c>Program.cs</c> builds it.</summary>
    public static IReadOnlyDictionary<string, TicketFactory> Factories()
    {
        return new TicketFactory[]
        {
            new ComplaintTicketFactory(),
            new ServiceRequestTicketFactory(),
            new MaintenanceTicketFactory(),
        }.ToDictionary(factory => factory.TypeKey);
    }

    public static Agent An()
    {
        return new Agent(AnId, "Nguyễn Văn An", "0901000004", "an@hotel.example", "an", "hash", "salt", Guest());
    }

    public static Agent Binh()
    {
        return new Agent(BinhId, "Trần Văn Bình", "0901000005", "binh@hotel.example", "binh", "hash", "salt", Guest());
    }

    /// <summary>
    /// Complaint 12, filed 20/11/2026 08:00, due 20/11/2026 17:00 (ticket 1 of the Q3 example), rebuilt in the
    /// given state as the repository would. The resolution and closing values must match the state.
    /// </summary>
    public static SupportTicket Ticket(
        TicketState state,
        int? assignedAgentId,
        DateTime? resolvedAt = null,
        string? resolutionNote = null,
        DateTime? closedAt = null)
    {
        return ComplaintTicket.Restore(new TicketSnapshot(
            Id: TicketId,
            CustomerId: CustomerId,
            RoomId: null,
            Title: "Phòng ồn",
            Description: "Phòng bên cạnh mở nhạc to cả đêm.",
            Priority: TicketPriority.High,
            State: state,
            AssignedAgentId: assignedAgentId,
            CreatedById: ManagerId,
            CreatedAt: Now,
            DueAt: new DateTime(2026, 11, 20, 17, 0, 0),
            ResolvedAt: resolvedAt,
            ResolutionNote: resolutionNote,
            ClosedAt: closedAt));
    }

    /// <summary>Ticket 12 resolved by An at <paramref name="resolvedAt"/>.</summary>
    public static SupportTicket ResolvedTicket(DateTime resolvedAt)
    {
        return Ticket(new ResolvedState(), AnId, resolvedAt, "Đã đổi phòng cho khách");
    }

    private static Department Guest()
    {
        return new Department(1, "GUEST", "Quan hệ khách hàng");
    }
}
