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
    public class ResourcesController : ControllerBase
    {
        private readonly IResourcesService resourcesService;

        public ResourcesController(IResourcesService _resourceService)
        {
            resourcesService = _resourceService;
        }

        [HttpGet("getAll")]
        public async Task<ActionResult<IEnumerable<ResourcesFullDTO>>> GetAllResourcesApi()
        {
            var resources = await resourcesService.GetAllResources();
            return Ok(resources);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ResourcesFullDTO>> GetResourceByIdApi(int id)
        {
            var resource = await resourcesService.GetResourcesById(id);
            if (resource == null)
            {
                return NotFound();
            }
            return Ok(resource);
        }

        [HttpGet("getAvailable")]
        public async Task<ActionResult<IEnumerable<ResourcesMinimalDTO>>> getAvaiableResorucesApi()
        {
            var resources = await resourcesService.GetAllAvaiableResources(30);
            return Ok(resources);
        }

        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPost("createroom")]
        public async Task<ActionResult<ResourcesMinimalDTO>> CreateResourceApi(ResourcesRoomCreateDTO resourceCreateDTO)
        {
            if (string.IsNullOrWhiteSpace(resourceCreateDTO.resource_name) || resourceCreateDTO.resource_name.Length > 50)
            {
                return BadRequest("Resource name is required and cannot exceed 50 characters.");
            }
            if (resourceCreateDTO.capacity < 1)
            {
                return BadRequest("Capacity must be at least 1.");
            }

            var resource = await resourcesService.CreateRoom(resourceCreateDTO);
            return CreatedAtAction(nameof(GetResourceByIdApi), new { id = resource.Id }, resource);
        }

        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPost("createEquipment")]
        public async Task<ActionResult<ResourcesMinimalDTO>> CreateEquipmentApi(ResourcesEquipmentCreateDTO resourceCreateDTO)
        {
            if (string.IsNullOrWhiteSpace(resourceCreateDTO.resource_name) || resourceCreateDTO.resource_name.Length > 50)
            {
                return BadRequest("Resource name is required and cannot exceed 50 characters.");
            }
            if (string.IsNullOrWhiteSpace(resourceCreateDTO.type))
            {
                return BadRequest("Equipment type is required.");
            }
            if (await resourcesService.GetResourcesById(resourceCreateDTO.ParentId) is null)
            {
                return BadRequest($"Parent resource {resourceCreateDTO.ParentId} does not exist.");
            }

            var resource = await resourcesService.CreateEquipment(resourceCreateDTO);
            return CreatedAtAction(nameof(GetResourceByIdApi), new { id = resource.Id }, resource);
        }

        /// <summary>Admin: creates a room or equipment resource with full configuration and professor assignment.</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPost("manage")]
        public async Task<ActionResult<ResourcesFullDTO>> CreateManagedResourceApi(ResourceUpsertDTO dto)
        {
            try
            {
                var created = await resourcesService.CreateManagedResource(dto);
                return CreatedAtAction(nameof(GetResourceByIdApi), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Admin: edits an existing room or equipment resource.</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ResourcesFullDTO>> UpdateManagedResourceApi(int id, ResourceUpsertDTO dto)
        {
            try
            {
                var updated = await resourcesService.UpdateManagedResource(id, dto);
                return updated is null ? NotFound("Resource not found.") : Ok(updated);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>Admin: soft-deletes a resource.</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteResourceApi(int id)
        {
            var deleted = await resourcesService.DeleteResource(id);
            return deleted ? NoContent() : NotFound("Resource not found.");
        }

        /// <summary>Admin or assigned Professor: activate or deactivate a resource.</summary>
        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpPut("{id:int}/status")]
        public async Task<ActionResult<ResourcesFullDTO>> SetResourceStatusApi(int id, ResourceStatusUpdateDTO update)
        {
            if (!User.TryGetUserId(out var callerUserId))
            {
                return Unauthorized();
            }

            try
            {
                var resource = await resourcesService.SetStatus(id, update.status, callerUserId, User.IsAdmin());
                return resource is null ? NotFound("Resource not found.") : Ok(resource);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>Returns blocked time intervals affecting a resource (including blocks on its parent room).</summary>
        [HttpGet("{id:int}/blocks")]
        public async Task<ActionResult<IEnumerable<ResourceBlockDTO>>> GetResourceBlocksApi(int id)
        {
            var blocks = await resourcesService.GetBlocksForResourceAsync(id);
            return Ok(blocks);
        }

        /// <summary>Admin or assigned Professor: lists blocked intervals across managed resources.</summary>
        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpGet("blocks")]
        public async Task<ActionResult<IEnumerable<ResourceBlockDTO>>> GetManagedBlocksApi([FromQuery] int? resourceId = null)
        {
            if (!User.TryGetUserId(out var callerUserId))
            {
                return Unauthorized();
            }

            var blocks = await resourcesService.GetManagedBlocksAsync(callerUserId, User.IsAdmin(), resourceId);
            return Ok(blocks);
        }

        /// <summary>Admin or assigned Professor: creates a blocked interval on a resource.</summary>
        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpPost("{id:int}/blocks")]
        public async Task<ActionResult<ResourceBlockDTO>> CreateResourceBlockApi(int id, CreateResourceBlockDTO dto)
        {
            if (!User.TryGetUserId(out var callerUserId))
            {
                return Unauthorized();
            }

            try
            {
                dto.resourceId = id;
                var block = await resourcesService.CreateBlockAsync(id, dto, callerUserId, User.IsAdmin());
                return Ok(block);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>Admin or assigned Professor: deletes a blocked interval.</summary>
        [Authorize(Roles = nameof(Role.PROFESSOR) + "," + nameof(Role.ADMIN))]
        [HttpDelete("blocks/{blockId:int}")]
        public async Task<IActionResult> DeleteResourceBlockApi(int blockId)
        {
            if (!User.TryGetUserId(out var callerUserId))
            {
                return Unauthorized();
            }

            try
            {
                var deleted = await resourcesService.DeleteBlockAsync(blockId, callerUserId, User.IsAdmin());
                return deleted ? NoContent() : NotFound("Blocked interval not found.");
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }
    }
}
