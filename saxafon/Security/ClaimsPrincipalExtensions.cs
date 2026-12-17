using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Shared;

namespace saxafon.Security
{
    /// <summary>Helper extensions for extracting identity, role, and ownership from a <see cref="ClaimsPrincipal"/>.</summary>
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>Attempts to read the authenticated user's positive integer ID from the JWT claims.</summary>
        public static bool TryGetUserId(this ClaimsPrincipal user, out int userId)
        {
            var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return int.TryParse(rawId, out userId) && userId > 0;
        }

        /// <summary>Returns <see langword="true"/> if the caller holds the <see cref="Role.ADMIN"/> role.</summary>
        public static bool IsAdmin(this ClaimsPrincipal user)
            => user.IsInRole(nameof(Role.ADMIN));

        /// <summary>Returns <see langword="true"/> if the caller holds the <see cref="Role.PROFESSOR"/> role.</summary>
        public static bool IsProfessor(this ClaimsPrincipal user)
            => user.IsInRole(nameof(Role.PROFESSOR));

        /// <summary>Returns <see langword="true"/> if the caller holds the <see cref="Role.PROFESSOR"/> or <see cref="Role.ADMIN"/> role.</summary>
        public static bool IsProfessorOrAdmin(this ClaimsPrincipal user)
            => user.IsProfessor() || user.IsAdmin();

        /// <summary>Returns <see langword="true"/> if the authenticated user's ID matches <paramref name="targetUserId"/>.</summary>
        public static bool IsOwner(this ClaimsPrincipal user, int targetUserId)
            => user.TryGetUserId(out var currentUserId) && currentUserId == targetUserId;

        /// <summary>Returns <see langword="true"/> if the caller is an admin or owns <paramref name="targetUserId"/>.</summary>
        public static bool IsOwnerOrAdmin(this ClaimsPrincipal user, int targetUserId)
            => user.IsAdmin() || user.IsOwner(targetUserId);
    }
}