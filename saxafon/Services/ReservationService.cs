using saxafon.Data;
using Shared.DTO;
using Microsoft.EntityFrameworkCore;
using saxafon.Models;
using System.Linq.Expressions;


namespace saxafon.Services
{

    public interface IReservationService
    {
        Task<IEnumerable<ReservationFullDTO>> GetAllReservations();
        Task<ReservationFullDTO?> GetReservationById(int id);
        Task<IEnumerable<ReservationFullDTO>> GetReservationByResourceId(int resourceId);
        Task<IEnumerable<ReservationFullDTO>> GetAllReservationByUserId(int UserID);
        Task<IEnumerable<ReservationFullDTO>> GetCurrentReservationByUserId(int UserId);
        Task<ReservationCancelResponseDTO> CancelReservation(ReservationCancelDTO reservation, int authenticatedUserId, bool isAdmin);
        Task<IEnumerable<ReservationViewDTO>> ShowCurrentWeekReservations(int resoruceId);

        Task<ReservationFullDTO> CreateReservation(ReservationCreateDTO reservation);

        Task<IEnumerable<ReservationApprovalItemDTO>> GetApprovalQueueAsync(Shared.ReservationStatus? statusFilter = null);
        Task<int> GetPendingApprovalCountAsync();
        Task<ReservationApprovalItemDTO> ApproveReservationAsync(int reservationId, int reviewerUserId, string? note = null);
        Task<ReservationApprovalItemDTO> RejectReservationAsync(int reservationId, int reviewerUserId, string? reason = null);

    }


    public class ReservationService : IReservationService
    {

        private readonly AppDbContext context;
        public ReservationService(AppDbContext _context)
        {
            context = _context;
        }

        // Single projection used by every query, so new fields are mapped in one place.
        private static readonly Expression<Func<Reservations, ReservationFullDTO>> ToFullDTO = r => new ReservationFullDTO(
            r.Id,
            r.ResourceId,
            r.UserId,
            r.purpose,
            r.status_rezervare,
            r.start_time,
            r.end_time,
            r.created_at,
            r.canceled_at,
            r.expected_attendees,
            r.reviewed_at,
            r.rejection_or_cancel_reason
        );
        private static readonly Func<Reservations, ReservationFullDTO> ToFullDTOCompiled = ToFullDTO.Compile();

        public async Task<IEnumerable<ReservationFullDTO>> GetAllReservations()
        {
            return await context.Reservations.Select(ToFullDTO).ToListAsync();
        }

        public async Task<ReservationFullDTO?> GetReservationById(int id)
        {
            return await context.Reservations.Where(r => r.Id == id).Select(ToFullDTO).FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<ReservationFullDTO>> GetReservationByResourceId(int resourceId)
        {
            return await context.Reservations.Where(r => r.ResourceId == resourceId).Select(ToFullDTO).ToListAsync();
        }

        public async Task<IEnumerable<ReservationFullDTO>> GetAllReservationByUserId(int UserID)
        {
            return await context.Reservations.Where(r => r.UserId == UserID).Select(ToFullDTO).ToListAsync();
        }

        public async Task<IEnumerable<ReservationFullDTO>> GetCurrentReservationByUserId(int UserId)
        {
            return await context.Reservations
                .Where(r => r.end_time > DateTime.UtcNow
                    && r.UserId == UserId
                    && r.status_rezervare != Shared.ReservationStatus.CANCELED
                    && r.status_rezervare != Shared.ReservationStatus.REJECTED)
                .Select(ToFullDTO)
                .ToListAsync();
        }

        public async Task<ReservationCancelResponseDTO> CancelReservation(ReservationCancelDTO reservation, int authenticatedUserId, bool isAdmin)
        {


            var query = await context.Reservations.FirstOrDefaultAsync(r => r.Id == reservation.id);

            if (query == null)
            {
                throw new KeyNotFoundException("Reservation not found.");
            }

            if (!isAdmin && (reservation.userId != authenticatedUserId || query.UserId != authenticatedUserId))
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this reservation.");
            }

            if (query.status_rezervare == Shared.ReservationStatus.CANCELED || query.status_rezervare == Shared.ReservationStatus.REJECTED)
            {
                throw new InvalidOperationException("This reservation can no longer be canceled.");
            }

            query.status_rezervare = Shared.ReservationStatus.CANCELED;
            query.canceled_at = DateTime.UtcNow;
            await context.SaveChangesAsync();

            return new ReservationCancelResponseDTO(
                query.Id,
                query.canceled_at ?? DateTime.UtcNow
            );
        }


        public async Task<IEnumerable<ReservationViewDTO>> ShowCurrentWeekReservations(int resoruceId)
        {
            int days = (int)(DateTime.Today.DayOfWeek + 6) % 7;
            DateTime StartofWeek = DateTime.Today.AddDays(-days);
            DateTime EndnofWeek = StartofWeek.AddDays(7);

            var query = context.Reservations
                .Where(r => r.ResourceId == resoruceId
                    && r.start_time >= StartofWeek
                    && r.end_time <= EndnofWeek
                    && r.status_rezervare != Shared.ReservationStatus.CANCELED
                    && r.status_rezervare != Shared.ReservationStatus.REJECTED)
                .Select(e => new ReservationViewDTO(
                    e.Id,
                    e.ResourceId,
                    e.start_time,
                    e.end_time
                ));

            return await query.ToListAsync();
        }

        public async Task<ReservationFullDTO> CreateReservation(ReservationCreateDTO reservation)
        {
            if (reservation.end_time <= reservation.start_time)
            {
                throw new ArgumentException("End time must be greater than start time.");
            }

            var startUtc = reservation.start_time.Kind == DateTimeKind.Utc
                ? reservation.start_time
                : DateTime.SpecifyKind(reservation.start_time, DateTimeKind.Local).ToUniversalTime();
            if (startUtc < DateTime.UtcNow)
            {
                throw new ArgumentException("Cannot create a booking in the past.");
            }

            var userExists = await context.Users.AnyAsync(u => u.Id == reservation.userId && u.deleted_at == null);
            if (!userExists)
            {
                throw new KeyNotFoundException("User not found.");
            }

            var resource = await context.Resources.FirstOrDefaultAsync(r => r.Id == reservation.resourceId && r.deleted_at == null);
            if (resource == null)
            {
                throw new KeyNotFoundException("Resource not found.");
            }
            if (resource.status != Shared.Status.ACTIVE)
            {
                throw new InvalidOperationException("This resource is not available for booking.");
            }

            // Booking duration rules
            var durationMinutes = (reservation.end_time - reservation.start_time).TotalMinutes;
            if (resource.min_booking_minutes.HasValue && durationMinutes < resource.min_booking_minutes.Value)
            {
                throw new ArgumentException($"The minimum booking duration is {resource.min_booking_minutes} minutes.");
            }
            if (resource.max_booking_minutes.HasValue && durationMinutes > resource.max_booking_minutes.Value)
            {
                throw new ArgumentException($"The maximum booking duration is {resource.max_booking_minutes} minutes.");
            }

            // Expected attendees are validated against the room capacity
            if (reservation.expected_attendees.HasValue)
            {
                if (reservation.expected_attendees.Value < 1)
                {
                    throw new ArgumentException("Expected attendees must be at least 1.");
                }
                if (resource is Rooms room && room.capacity.HasValue && reservation.expected_attendees.Value > room.capacity.Value)
                {
                    throw new ArgumentException($"Expected attendees exceed the room capacity ({room.capacity}).");
                }
            }

            // Concurrent bookings on the same time frame
            var overlapping = await context.Reservations.CountAsync(r => r.ResourceId == reservation.resourceId
                && r.start_time < reservation.end_time
                && r.end_time > reservation.start_time
                && r.status_rezervare != Shared.ReservationStatus.CANCELED
                && r.status_rezervare != Shared.ReservationStatus.REJECTED);

            if (overlapping >= resource.max_concurrent_bookings)
            {
                throw new InvalidOperationException("The reservation time overlaps with an existing reservation.");
            }

            // Weekly limit per user (week = Monday..Sunday of the reservation start)
            if (resource.max_bookings_per_user_per_week.HasValue)
            {
                int offset = ((int)reservation.start_time.DayOfWeek + 6) % 7;
                var weekStart = reservation.start_time.Date.AddDays(-offset);
                var weekEnd = weekStart.AddDays(7);

                var userBookingsThisWeek = await context.Reservations.CountAsync(r => r.ResourceId == reservation.resourceId
                    && r.UserId == reservation.userId
                    && r.start_time >= weekStart
                    && r.start_time < weekEnd
                    && r.status_rezervare != Shared.ReservationStatus.CANCELED
                    && r.status_rezervare != Shared.ReservationStatus.REJECTED);

                if (userBookingsThisWeek >= resource.max_bookings_per_user_per_week.Value)
                {
                    throw new InvalidOperationException($"You can book this resource at most {resource.max_bookings_per_user_per_week} times per week.");
                }
            }

            var query = context.Reservations.Add(new Reservations
            {

                Id = 0,
                ResourceId = reservation.resourceId,
                UserId = reservation.userId,
                purpose = reservation.prupose,
                status_rezervare = resource.is_approval_needed ? Shared.ReservationStatus.PENDING : Shared.ReservationStatus.CONFIRMED,
                start_time = reservation.start_time,
                end_time = reservation.end_time,
                expected_attendees = reservation.expected_attendees,
                created_at = DateTime.UtcNow,
                canceled_at = null
            });
            await context.SaveChangesAsync();

            return ToFullDTOCompiled(query.Entity);
        }

        public async Task<IEnumerable<ReservationApprovalItemDTO>> GetApprovalQueueAsync(Shared.ReservationStatus? statusFilter = null)
        {
            var query = context.Reservations
                .AsNoTracking()
                .Include(r => r.Resource)
                    .ThenInclude(res => res.Parent)
                .Include(r => r.user)
                .Include(r => r.approved_by_user)
                .Where(r => r.Resource.is_approval_needed
                    || r.status_rezervare == Shared.ReservationStatus.PENDING
                    || r.reviewed_at != null);

            if (statusFilter.HasValue)
            {
                query = query.Where(r => r.status_rezervare == statusFilter.Value);
            }

            var items = await query.ToListAsync();

            return items
                .OrderBy(r => r.status_rezervare == Shared.ReservationStatus.PENDING ? 0 : 1)
                .ThenByDescending(r => r.created_at)
                .Select(MapToApprovalItemDTO)
                .ToList();
        }

        public async Task<int> GetPendingApprovalCountAsync()
        {
            return await context.Reservations
                .CountAsync(r => r.status_rezervare == Shared.ReservationStatus.PENDING);
        }

        public async Task<ReservationApprovalItemDTO> ApproveReservationAsync(int reservationId, int reviewerUserId, string? note = null)
        {
            var reservation = await context.Reservations
                .Include(r => r.Resource)
                    .ThenInclude(res => res.Parent)
                .Include(r => r.user)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservation == null)
            {
                throw new KeyNotFoundException("Reservation not found.");
            }

            if (reservation.status_rezervare != Shared.ReservationStatus.PENDING)
            {
                throw new InvalidOperationException("Only pending reservations can be approved.");
            }

            var confirmedOverlap = await context.Reservations.CountAsync(r =>
                r.Id != reservation.Id
                && r.ResourceId == reservation.ResourceId
                && r.start_time < reservation.end_time
                && r.end_time > reservation.start_time
                && r.status_rezervare == Shared.ReservationStatus.CONFIRMED);

            if (confirmedOverlap >= Math.Max(1, reservation.Resource.max_concurrent_bookings))
            {
                throw new InvalidOperationException("Cannot approve this request because the time slot is already occupied by confirmed bookings.");
            }

            var reviewer = await context.Users.FirstOrDefaultAsync(u => u.Id == reviewerUserId && u.deleted_at == null);
            if (reviewer == null)
            {
                throw new KeyNotFoundException("Reviewer account not found.");
            }

            reservation.status_rezervare = Shared.ReservationStatus.CONFIRMED;
            reservation.approved_by_user_id = reviewerUserId;
            reservation.approved_by_user = reviewer;
            reservation.reviewed_at = DateTime.UtcNow;
            reservation.rejection_or_cancel_reason = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

            await context.SaveChangesAsync();
            return MapToApprovalItemDTO(reservation);
        }

        public async Task<ReservationApprovalItemDTO> RejectReservationAsync(int reservationId, int reviewerUserId, string? reason = null)
        {
            var reservation = await context.Reservations
                .Include(r => r.Resource)
                    .ThenInclude(res => res.Parent)
                .Include(r => r.user)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservation == null)
            {
                throw new KeyNotFoundException("Reservation not found.");
            }

            if (reservation.status_rezervare != Shared.ReservationStatus.PENDING)
            {
                throw new InvalidOperationException("Only pending reservations can be rejected.");
            }

            var reviewer = await context.Users.FirstOrDefaultAsync(u => u.Id == reviewerUserId && u.deleted_at == null);
            if (reviewer == null)
            {
                throw new KeyNotFoundException("Reviewer account not found.");
            }

            reservation.status_rezervare = Shared.ReservationStatus.REJECTED;
            reservation.approved_by_user_id = reviewerUserId;
            reservation.approved_by_user = reviewer;
            reservation.reviewed_at = DateTime.UtcNow;
            reservation.rejection_or_cancel_reason = string.IsNullOrWhiteSpace(reason)
                ? "Rejected by professor."
                : reason.Trim();

            await context.SaveChangesAsync();
            return MapToApprovalItemDTO(reservation);
        }

        private static ReservationApprovalItemDTO MapToApprovalItemDTO(Reservations r)
        {
            var eq = r.Resource as Equipments;
            var rm = r.Resource as Rooms;

            var category = !string.IsNullOrWhiteSpace(eq?.type) ? eq.type : "Room";

            string location;
            if (!string.IsNullOrWhiteSpace(rm?.buildingId))
            {
                location = $"Building {rm.buildingId}";
            }
            else if (r.Resource.Parent is not null)
            {
                var parentRoom = r.Resource.Parent as Rooms;
                var building = !string.IsNullOrWhiteSpace(parentRoom?.buildingId)
                    ? $"Building {parentRoom.buildingId} · "
                    : string.Empty;
                location = $"{building}{r.Resource.Parent.resource_name}";
            }
            else
            {
                location = "Campus Lab";
            }

            var studentName = $"{r.user.first_name} {r.user.last_name}".Trim();
            var reviewerName = r.approved_by_user is not null
                ? $"{r.approved_by_user.first_name} {r.approved_by_user.last_name}".Trim()
                : null;

            return new ReservationApprovalItemDTO(
                r.Id,
                r.ResourceId,
                r.Resource.resource_name,
                category,
                location,
                r.Resource.is_approval_needed,
                r.UserId,
                studentName,
                r.user.email,
                r.purpose,
                r.status_rezervare,
                r.start_time,
                r.end_time,
                r.created_at,
                r.expected_attendees,
                r.approved_by_user_id,
                reviewerName,
                r.reviewed_at,
                r.rejection_or_cancel_reason
            );
        }
    }
}