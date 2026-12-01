using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Interfaces;

public interface IReportService
{
    Task<ReportsOverviewDto> GetReportsOverviewAsync(
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ParticipantReportRowDto>> GetEventParticipantsReportAsync(
        Guid eventId,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}

public interface IAttendanceService
{
    Task<BookingDto> UpdateAttendanceAsync(
        Guid bookingId,
        AttendanceStatus attendanceStatus,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
