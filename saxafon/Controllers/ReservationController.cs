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
        public async Task<ActionResult<IEnumerable<ReservationFullDTO>>> getAllReservationApi()
        {
            var result = await reservationService.GetAllReservations();
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReservationFullDTO>> getReservationByIdApi(int id)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }

            var result = await reservationService.GetReservationById(id);
            if (result == null)
            {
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
            if (User.IsProfessorOrAdmin())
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
        public async Task<ActionResult<ReservationCancelResponseDTO>> CancelReservationApi(ReservationCancelDTO reservation)
        {
            if (!User.TryGetUserId(out var currentUserId))
            {
                return Unauthorized();
            }

            var isAdmin = User.IsAdmin();
            var isProfessor = User.IsProfessor();
            if (!isAdmin && !isProfessor && reservation.userId != currentUserId)
            {
                return Forbid();
            }

            try
            {
                var result = await reservationService.CancelReservation(reservation, currentUserId, isAdmin, isProfessor);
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
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpGet("thisWeek")]
        public async Task<ActionResult<IEnumerable<ReservationViewDTO>>> ShowCurrentWeekReservationsApi([FromQuery] int resourceId)
        {
            var result = await reservationService.ShowCurrentWeekReservations(resourceId);
            return Ok(result);
        }


        [HttpPost("create")]
        public async Task<ActionResult<ReservationFullDTO>> CreateReservationApi(ReservationCreateDTO reservation)
        {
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

        // ------------------------------------------------------------------
        // Professor / Admin approval endpoints
        // ------------------------------------------------------------------

        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpGet("approvals")]
        public async Task<ActionResult<IEnumerable<ReservationApprovalItemDTO>>> GetApprovalQueueApi([FromQuery] ReservationStatus? status = null)
        {
            if (!User.TryGetUserId(out var callerUserId))
            {
                return Unauthorized();
            }

            var result = await reservationService.GetApprovalQueueAsync(callerUserId, User.IsAdmin(), status);
            return Ok(result);
        }

        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpGet("approvals/pending-count")]
        public async Task<ActionResult<int>> GetPendingApprovalCountApi()
        {
            if (!User.TryGetUserId(out var callerUserId))
            {
                return Unauthorized();
            }

            var count = await reservationService.GetPendingApprovalCountAsync(callerUserId, User.IsAdmin());
            return Ok(count);
        }

        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpPost("{id:int}/approve")]
        public async Task<ActionResult<ReservationApprovalItemDTO>> ApproveReservationApi(int id, [FromBody] ReservationReviewRequestDTO? review = null)
        {
            if (!User.TryGetUserId(out var reviewerUserId))
            {
                return Unauthorized();
            }

            try
            {
                var result = await reservationService.ApproveReservationAsync(id, reviewerUserId, User.IsAdmin(), review?.reason);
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
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpPost("{id:int}/reject")]
        public async Task<ActionResult<ReservationApprovalItemDTO>> RejectReservationApi(int id, [FromBody] ReservationReviewRequestDTO? review = null)
        {
            if (!User.TryGetUserId(out var reviewerUserId))
            {
                return Unauthorized();
            }

            try
            {
                var result = await reservationService.RejectReservationAsync(id, reviewerUserId, User.IsAdmin(), review?.reason);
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
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

    }
}