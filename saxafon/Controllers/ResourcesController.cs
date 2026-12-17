using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared;
using Shared.DTO;
using saxafon.Models;
using saxafon.Services;

namespace saxafon.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ResourcesController : ControllerBase
    {

        private readonly IResourcesService resourcesService;
        public ResourcesController(IResourcesService _resourceService) {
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
        public async Task<ActionResult<IEnumerable<ResourcesMinimalDTO>>> getAvaiableResorucesApi() { 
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

        /// <summary>Admin: activate or deactivate a resource (inactive resources cannot be booked).</summary>
        [Authorize(Roles = nameof(Role.ADMIN))]
        [HttpPut("{id:int}/status")]
        public async Task<ActionResult<ResourcesFullDTO>> SetResourceStatusApi(int id, ResourceStatusUpdateDTO update)
        {
            var resource = await resourcesService.SetStatus(id, update.status);
            return resource is null ? NotFound("Resource not found.") : Ok(resource);
        }


    }
}
