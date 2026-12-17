using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using saxafon.Models;
using saxafon.Security;
using saxafon.Services;
using Shared;
using Shared.DTO;


namespace saxafon.Controllers
{

    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {

        private readonly IUserService userService;
        public UserController(IUserService _userService)
        {
            userService = _userService;
        }


        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpGet("getUser")]
        public async Task<ActionResult<IEnumerable<UserMinDTO>>> getUsers()
        {
            return Ok(await userService.GetAllUsers());

        }

        /// <summary>Admin: returns users with their booking snooze status.</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpGet("manage")]
        public async Task<ActionResult<IEnumerable<AdminUserDTO>>> GetUsersForAdminApi()
        {
            return Ok(await userService.GetUsersForAdminAsync());
        }

        /// <summary>Admin: toggles a non-admin user's role between USER and PROFESSOR. The new role applies at the user's next sign-in.</summary>
        /// <response code="200">The updated user.</response>
        /// <response code="400">Validation failed or target is an admin.</response>
        /// <response code="404">No active user with this id.</response>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPut("{id:int}/role")]
        [ProducesResponseType(typeof(UserMinDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserMinDTO>> SetUserRoleApi(int id, UserRoleUpdateDTO update)
        {
            if (!User.TryGetUserId(out var adminId))
            {
                return Unauthorized();
            }

            var result = await userService.SetRole(adminId, id, update.role);
            return result.IsSuccess ? Ok(result.Value) : MapFailure(result);
        }

        /// <summary>Admin: sets or clears a temporary booking snooze on a non-admin user.</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPut("{id:int}/snooze")]
        [ProducesResponseType(typeof(AdminUserDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminUserDTO>> SetUserSnoozeApi(int id, UserSnoozeUpdateDTO update)
        {
            if (!User.TryGetUserId(out var adminId))
            {
                return Unauthorized();
            }

            var result = await userService.SetBookingSnooze(adminId, id, update);
            return result.IsSuccess ? Ok(result.Value) : MapFailure(result);
        }

        [HttpGet("getUserId/{id}")]
        public async Task<ActionResult<UserMinDTO>> getUserById(int id)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwnerOrAdmin(id))
            {
                return Forbid();
            }

            var user = await userService.GetUserById(id);
            if (user == null)
            {
                return NotFound();
            }
            return Ok(user);
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<ActionResult<UserResponseAuthDTO>> createUser(UserRegisterDTO userRegisterDTO)
        {
            try
            {
                var authResponse = await userService.CreateUser(userRegisterDTO);
                return CreatedAtAction(nameof(getUserById), new { id = authResponse.id }, authResponse);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<UserResponseAuthDTO>> loginUser(UserLoginDTO userLogin)
        {
            var user = await userService.LoginUser(userLogin);
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid credentials" });
            }
            return Ok(user);
        }


        // ------------------------------------------------------------------
        // Profile & account settings
        // ------------------------------------------------------------------

        /// <summary>Returns the full profile and settings of a user.</summary>
        /// <response code="200">The user profile.</response>
        /// <response code="403">Authenticated user is not allowed to access this profile.</response>
        /// <response code="404">No active user with this id.</response>
        [HttpGet("{id:int}/profile")]
        [ProducesResponseType(typeof(UserProfileDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserProfileDTO>> GetUserProfileApi(int id)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwnerOrAdmin(id))
            {
                return Forbid();
            }

            var profile = await userService.GetUserProfile(id);
            if (profile == null)
            {
                return NotFound(BuildProblem(StatusCodes.Status404NotFound, $"User with id {id} was not found.", new Dictionary<string, string[]>()));
            }
            return Ok(profile);
        }

        /// <summary>Updates first/last name, username, email and phone number.</summary>
        /// <response code="200">The updated profile.</response>
        /// <response code="400">Validation failed.</response>
        /// <response code="403">Authenticated user is not allowed to update this profile.</response>
        /// <response code="404">No active user with this id.</response>
        /// <response code="409">Username and/or email already used by another account (see <c>errors.user_name</c> / <c>errors.email</c>).</response>
        [HttpPut("{id:int}/profile")]
        [ProducesResponseType(typeof(UserProfileDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserProfileDTO>> UpdateUserProfileApi(int id, UpdateUserProfileDTO profile)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwner(id))
            {
                return Forbid();
            }

            var result = await userService.UpdateUserProfile(id, profile);
            return result.IsSuccess ? Ok(result.Value) : MapFailure(result);
        }

        /// <summary>Updates notification and appearance settings.</summary>
        /// <response code="200">The updated profile, including settings.</response>
        /// <response code="400">Validation failed.</response>
        /// <response code="403">Authenticated user is not allowed to update these settings.</response>
        /// <response code="404">No active user with this id.</response>
        [HttpPut("{id:int}/settings")]
        [ProducesResponseType(typeof(UserProfileDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserProfileDTO>> UpdateUserSettingsApi(int id, UpdateUserSettingsDTO settings)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwner(id))
            {
                return Forbid();
            }

            var result = await userService.UpdateUserSettings(id, settings);
            return result.IsSuccess ? Ok(result.Value) : MapFailure(result);
        }

        /// <summary>Changes the password after verifying the current one.</summary>
        /// <response code="204">Password changed.</response>
        /// <response code="400">Validation failed or current password is incorrect (see <c>errors.current_password</c>).</response>
        /// <response code="403">Authenticated user is not allowed to change this password.</response>
        /// <response code="404">No active user with this id.</response>
        [HttpPut("{id:int}/password")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ChangePasswordApi(int id, ChangePasswordDTO password)
        {
            if (!User.TryGetUserId(out _))
            {
                return Unauthorized();
            }
            if (!User.IsOwner(id))
            {
                return Forbid();
            }

            var result = await userService.ChangePassword(id, password);
            return result.IsSuccess ? NoContent() : MapFailure(result);
        }


        /// <summary>
        /// Maps a failed service result to an HTTP response. The body is a ValidationProblemDetails
        /// (same shape as automatic 400 model-validation responses), deserializable as Shared.DTO.ApiErrorDTO.
        /// </summary>
        private ActionResult MapFailure<T>(UserOperationResult<T> result)
        {
            return result.Status switch
            {
                UserOperationStatus.NotFound => NotFound(BuildProblem(StatusCodes.Status404NotFound, result.Message, result.Errors)),
                UserOperationStatus.Conflict => Conflict(BuildProblem(StatusCodes.Status409Conflict, result.Message, result.Errors)),
                UserOperationStatus.ValidationFailed => BadRequest(BuildProblem(StatusCodes.Status400BadRequest, result.Message, result.Errors)),
                _ => throw new InvalidOperationException($"Cannot map successful result status '{result.Status}' to an error response.")
            };
        }

        private static ValidationProblemDetails BuildProblem(int status, string? title, IReadOnlyDictionary<string, string[]> errors)
        {
            return new ValidationProblemDetails(errors.ToDictionary(e => e.Key, e => e.Value))
            {
                Status = status,
                Title = title
            };
        }
    }
}