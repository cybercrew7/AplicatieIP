using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared;
using Shared.DTO;
using saxafon.Security;
using saxafon.Services;

namespace saxafon.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ReservationController : ControllerBase
    {
        private readonly IReservationService reservationService;
        public ReservationController(IReservationService _reservationService)
        {
            reservationService = _reservationService;
        }


        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpGet("getAll")]
        public async Task<ActionResult<IEnumerable<ReservationFullDTO>>> getAllReservationApi() {
            var result = await  reservationService.GetAllReservations();
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReservationFullDTO>> getReservationByIdApi(int id) {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }

            var result = await reservationService.GetReservationById(id);
            if (result == null) {
                return NotFound();
            }
            if (!User.IsOwnerOrAdmin(result.userId))
            {
                return Forbid();
            }
            return Ok(result);
        }

        [HttpGet("resource/{resourceId:int}")]
        public async Task<ActionResult<IEnumerable<ReservationFullDTO>>> getReservationByResourceIdApi(int resourceId)
        {
            if (!User.TryGetUserId(out var currentUserId))
            {
                return Unauthorized();
            }

            var result = await reservationService.GetReservationByResourceId(resourceId);
            if (User.IsAdmin())
            {
                return Ok(result);
            }

            // Non-admins only see slot availability metadata for other users' bookings (no userId/purpose/review PII).
            var sanitized = result.Select(r => r.userId == currentUserId
                ? r
                : new ReservationFullDTO(
                    r.id,
                    r.resourceId,
                    0,
                    null,
                    r.status_rezervare,
                    r.start_time,
                    r.end_time,
                    default,
                    null,
                    null,
                    null,
                    null));
            return Ok(sanitized);
        }



        [HttpGet("user/{userId:int}")]
        public async Task<ActionResult<IEnumerable<ReservationFullDTO>>> geAlltReservationByUserIdApi(int userId)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwnerOrAdmin(userId))
            {
                return Forbid();
            }

            var result = await reservationService.GetAllReservationByUserId(userId);
            return Ok(result);
        }



        [HttpGet("current/{userId:int}")]
        public async Task<ActionResult<IEnumerable<ReservationFullDTO>>> GetCurrentReservationByUserIdApi(int userId)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwnerOrAdmin(userId))
            {
                return Forbid();
            }

            var result = await reservationService.GetCurrentReservationByUserId(userId);
            return Ok(result);
        }

        [HttpPost("cancel")]
        public async Task<ActionResult<ReservationCancelResponseDTO>> CancelReservationApi(ReservationCancelDTO reservation) { 
            if (!User.TryGetUserId(out var currentUserId))
            {
                return Unauthorized();
            }

            var isAdmin = User.IsAdmin();
            if (!isAdmin && reservation.userId != currentUserId)
            {
                return Forbid();
            }

            try
            {
                var result = await reservationService.CancelReservation(reservation, currentUserId, isAdmin);
                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpGet("thisWeek")]
        public async Task<ActionResult<IEnumerable<ReservationViewDTO>>> ShowCurrentWeekReservationsApi([FromQuery] int resourceId)
        {
            var result = await reservationService.ShowCurrentWeekReservations(resourceId);
            return Ok(result);
        }
        

        [HttpPost("create")]
        public async Task<ActionResult<ReservationFullDTO>> CreateReservationApi(ReservationCreateDTO reservation) {
            if (!User.TryGetUserId(out var currentUserId))
            {
                return Unauthorized();
            }

            var isAdmin = User.IsAdmin();
            if (!isAdmin && reservation.userId != currentUserId)
            {
                return Forbid();
            }

            try
            {
                var result = await reservationService.CreateReservation(reservation);
                return CreatedAtAction(nameof(getReservationByIdApi), new { id = result.id }, result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        /// <summary>Admin: approve a PENDING reservation (status becomes CONFIRMED).</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPost("{id:int}/approve")]
        public Task<ActionResult<ReservationFullDTO>> ApproveReservationApi(int id, ReservationReviewDTO? review)
            => ReviewAsync(id, approve: true, review?.reason);

        /// <summary>Admin: reject a PENDING reservation; a reason is required.</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPost("{id:int}/reject")]
        public Task<ActionResult<ReservationFullDTO>> RejectReservationApi(int id, ReservationReviewDTO review)
            => ReviewAsync(id, approve: false, review.reason);

        private async Task<ActionResult<ReservationFullDTO>> ReviewAsync(int id, bool approve, string? reason)
        {
            if (!User.TryGetUserId(out var adminId))
            {
                return Unauthorized();
            }

            try
            {
                return Ok(await reservationService.ReviewReservation(id, adminId, approve, reason));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

    }
}
