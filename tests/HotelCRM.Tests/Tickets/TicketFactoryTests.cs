using HotelCRM.BLL.Factories;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.Tests.Tickets;

/// <summary>Factory Method: each registered factory creates its own kind of ticket behind the common creator type.</summary>
public class TicketFactoryTests
{
    [Theory]
    [Trait("TC", "TC1-10")]
    [InlineData("Complaint", typeof(ComplaintTicket), 24, "GUEST", 50)]
    [InlineData("ServiceRequest", typeof(ServiceRequestTicket), 8, "HOUSE", 10)]
    [InlineData("Maintenance", typeof(MaintenanceTicket), 12, "ENG", 10)]
    public void Create_RegisteredType_ReturnsMatchingSubclass(
        string typeKey, Type expectedClass, int expectedHours, string expectedDepartment, int expectedPoints)
    {
        // Arrange: the table as Program.cs builds it, used only through the abstract creator.
        TicketFactory factory = TicketFactory.Find(TicketTestData.Factories(), typeKey);

        // Act
        SupportTicket ticket = factory.Create(
            TicketTestData.CustomerId, "Phiếu thử", "Mô tả", TicketPriority.Medium, TicketTestData.Standard,
            TicketTestData.ManagerId, TicketTestData.Now, roomId: 305);

        // Assert
        Assert.IsType(expectedClass, ticket);
        Assert.Equal(typeKey, ticket.TypeName);
        Assert.Equal(expectedHours, ticket.BaseSlaHours);
        Assert.Equal(expectedDepartment, ticket.HandlingDepartmentCode);
        Assert.Equal(expectedPoints, ticket.GoodwillPoints);
    }

    [Fact]
    [Trait("TC", "TC1-10")]
    public void Find_UnregisteredType_ThrowsBusinessRule()
    {
        // Arrange: LostItem has no factory in the table yet.
        IReadOnlyDictionary<string, TicketFactory> factories = TicketTestData.Factories();

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(
            () => TicketFactory.Find(factories, "LostItem"));

        // Assert
        Assert.Equal("Không tìm thấy loại phiếu yêu cầu đã chọn.", error.Message);
    }

    // frm102 marks "(bắt buộc)" from these flags: only a complaint needs a description, only maintenance a room
    // (Q4 and the constructors of ComplaintTicket, MaintenanceTicket).
    [Theory]
    [InlineData("Complaint", true, false)]
    [InlineData("ServiceRequest", false, false)]
    [InlineData("Maintenance", false, true)]
    public void RequiredFields_RegisteredType_MatchTheKindsRules(string typeKey, bool needsDescription, bool needsRoom)
    {
        // Act
        TicketFactory factory = TicketFactory.Find(TicketTestData.Factories(), typeKey);

        // Assert
        Assert.Equal(needsDescription, factory.RequiresDescription);
        Assert.Equal(needsRoom, factory.RequiresRoom);
    }
}
