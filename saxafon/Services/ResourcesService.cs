using Microsoft.EntityFrameworkCore;
using saxafon.Data;
using saxafon.Models;
using Shared;
using Shared.DTO;

namespace saxafon.Services
{
    public interface IResourcesService
    {
        Task<IEnumerable<ResourcesFullDTO>> GetAllResources();
        Task<IEnumerable<ResourcesMinimalDTO>> GetAllAvaiableResources(int limit = -1);
        Task<ResourcesFullDTO?> GetResourcesById(int id);
        Task<ResourcesMinimalDTO> CreateRoom(ResourcesRoomCreateDTO roomCreateDTO);
        Task<ResourcesMinimalDTO> CreateEquipment(ResourcesEquipmentCreateDTO createEquipment);

        Task<ResourcesFullDTO> CreateManagedResource(ResourceUpsertDTO dto);
        Task<ResourcesFullDTO?> UpdateManagedResource(int id, ResourceUpsertDTO dto);
        Task<bool> DeleteResource(int id);

        /// <summary>Activates/deactivates a resource; null when it does not exist.</summary>
        Task<ResourcesFullDTO?> SetStatus(int id, Status status, int callerUserId, bool isAdmin);

        Task<IEnumerable<ResourceBlockDTO>> GetBlocksForResourceAsync(int resourceId);
        Task<IEnumerable<ResourceBlockDTO>> GetManagedBlocksAsync(int callerUserId, bool isAdmin, int? resourceId = null);
        Task<ResourceBlockDTO> CreateBlockAsync(int resourceId, CreateResourceBlockDTO dto, int callerUserId, bool isAdmin);
        Task<bool> DeleteBlockAsync(int blockId, int callerUserId, bool isAdmin);
    }

    public class ResourcesService : IResourcesService
    {
        private readonly AppDbContext context;

        public ResourcesService(AppDbContext _context)
        {
            context = _context;
        }

        public static int? GetEffectiveProfessorId(Resources r)
            => r.assigned_professor_id ?? r.Parent?.assigned_professor_id;

        private static string? FormatUserName(User? user)
            => user is null ? null : $"{user.first_name} {user.last_name}".Trim();

        private static ResourcesFullDTO MapToFullDTO(Resources r)
        {
            var eq = r as Equipments;
            var rm = r as Rooms;

            var effectiveProfessor = r.assigned_professor_id.HasValue
                ? r.assigned_professor
                : r.Parent?.assigned_professor;
            var effectiveProfessorId = r.assigned_professor_id ?? r.Parent?.assigned_professor_id;

            return new ResourcesFullDTO(
                r.Id,
                r.resource_name,
                r.ParentId,
                r.status,
                eq?.type,
                r.is_approval_needed,
                r.created_at,
                r.updated_at,
                r.deleted_at,
                eq?.equipment_model,
                r.description,
                eq?.serial_number,
                eq?.inventory_code,
                rm?.capacity,
                rm?.buildingId,
                r.image_url,
                Math.Max(1, r.max_concurrent_bookings),
                r.min_booking_minutes,
                r.max_booking_minutes,
                r.max_bookings_per_user_per_week,
                r.assigned_professor_id,
                FormatUserName(r.assigned_professor),
                effectiveProfessorId,
                FormatUserName(effectiveProfessor));
        }

        private static ResourcesMinimalDTO MapToMinimalDTO(Resources r)
        {
            var eq = r as Equipments;
            var rm = r as Rooms;
            return new ResourcesMinimalDTO(
                r.Id,
                r.resource_name,
                r.ParentId,
                r.status,
                r.is_approval_needed,
                eq?.type,
                eq?.equipment_model,
                r.description,
                eq?.serial_number,
                eq?.inventory_code,
                rm?.capacity,
                rm?.buildingId,
                r.image_url);
        }

        private static ResourceBlockDTO MapBlockDTO(ResourceBlock b) => new(
            b.Id,
            b.ResourceId,
            b.Resource.resource_name,
            b.CreatedByUserId,
            FormatUserName(b.CreatedByUser) ?? $"User #{b.CreatedByUserId}",
            b.start_time,
            b.end_time,
            b.reason,
            b.created_at);

        private IQueryable<Resources> QueryActiveResources() => context.Resources
            .Where(e => e.deleted_at == null)
            .Include(e => e.assigned_professor)
            .Include(e => e.Parent)
                .ThenInclude(p => p!.assigned_professor);

        public async Task<IEnumerable<ResourcesFullDTO>> GetAllResources()
        {
            var entities = await QueryActiveResources().AsNoTracking().ToListAsync();
            return entities.Select(MapToFullDTO);
        }

        public async Task<IEnumerable<ResourcesMinimalDTO>> GetAllAvaiableResources(int limit = -1)
        {
            var query = context.Resources
                .AsNoTracking()
                .Where(e => e.deleted_at == null && e.status == Status.ACTIVE);
            if (limit > 0)
            {
                query = query.Take(limit);
            }

            var entities = await query.ToListAsync();
            return entities.Select(MapToMinimalDTO);
        }

        public async Task<ResourcesFullDTO?> GetResourcesById(int id)
        {
            var resource = await QueryActiveResources()
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);
            return resource is null ? null : MapToFullDTO(resource);
        }

        public async Task<ResourcesMinimalDTO> CreateRoom(ResourcesRoomCreateDTO roomCreateDTO)
        {
            var room = new Rooms
            {
                resource_name = roomCreateDTO.resource_name.Trim(),
                status = roomCreateDTO.status,
                is_approval_needed = roomCreateDTO.is_approval_needed,
                description = string.IsNullOrWhiteSpace(roomCreateDTO.description) ? null : roomCreateDTO.description.Trim(),
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow,
                capacity = roomCreateDTO.capacity,
                buildingId = string.IsNullOrWhiteSpace(roomCreateDTO.buildingId) ? null : roomCreateDTO.buildingId.Trim()
            };
            context.Resources.Add(room);
            await context.SaveChangesAsync();
            return MapToMinimalDTO(room);
        }

        public async Task<ResourcesMinimalDTO> CreateEquipment(ResourcesEquipmentCreateDTO createEquipment)
        {
            var equipment = new Equipments
            {
                resource_name = createEquipment.resource_name.Trim(),
                ParentId = createEquipment.ParentId,
                status = createEquipment.status,
                is_approval_needed = createEquipment.is_approval_needed,
                type = createEquipment.type.Trim(),
                equipment_model = string.IsNullOrWhiteSpace(createEquipment.equipment_model) ? null : createEquipment.equipment_model.Trim(),
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow,
                description = string.IsNullOrWhiteSpace(createEquipment.description) ? null : createEquipment.description.Trim(),
                serial_number = string.IsNullOrWhiteSpace(createEquipment.serial_number) ? null : createEquipment.serial_number.Trim(),
                inventory_code = string.IsNullOrWhiteSpace(createEquipment.inventory_code) ? null : createEquipment.inventory_code.Trim()
            };

            context.Resources.Add(equipment);
            await context.SaveChangesAsync();
            return MapToMinimalDTO(equipment);
        }

        public async Task<ResourcesFullDTO> CreateManagedResource(ResourceUpsertDTO dto)
        {
            await ValidateResourceUpsertAsync(null, dto);

            var now = DateTime.UtcNow;
            Resources entity = dto.is_room
                ? new Rooms
                {
                    capacity = dto.capacity,
                    buildingId = TrimOrNull(dto.buildingId)
                }
                : new Equipments
                {
                    ParentId = dto.ParentId,
                    type = dto.type!.Trim(),
                    equipment_model = TrimOrNull(dto.equipment_model),
                    serial_number = TrimOrNull(dto.serial_number),
                    inventory_code = TrimOrNull(dto.inventory_code)
                };

            entity.resource_name = dto.resource_name.Trim();
            entity.status = dto.status;
            entity.is_approval_needed = dto.is_approval_needed;
            entity.description = TrimOrNull(dto.description);
            entity.image_url = TrimOrNull(dto.image_url);
            entity.max_concurrent_bookings = Math.Max(1, dto.max_concurrent_bookings);
            entity.min_booking_minutes = dto.min_booking_minutes;
            entity.max_booking_minutes = dto.max_booking_minutes;
            entity.max_bookings_per_user_per_week = dto.max_bookings_per_user_per_week;
            entity.assigned_professor_id = dto.assigned_professor_id;
            entity.created_at = now;
            entity.updated_at = now;

            context.Resources.Add(entity);
            await context.SaveChangesAsync();

            return (await GetResourcesById(entity.Id))!;
        }

        public async Task<ResourcesFullDTO?> UpdateManagedResource(int id, ResourceUpsertDTO dto)
        {
            var existing = await context.Resources.FirstOrDefaultAsync(r => r.Id == id && r.deleted_at == null);
            if (existing is null)
            {
                return null;
            }

            // Preserve discriminator type (Room vs Equipment) on edit.
            dto.is_room = existing is Rooms;
            await ValidateResourceUpsertAsync(id, dto);

            existing.resource_name = dto.resource_name.Trim();
            existing.status = dto.status;
            existing.is_approval_needed = dto.is_approval_needed;
            existing.description = TrimOrNull(dto.description);
            existing.image_url = TrimOrNull(dto.image_url);
            existing.max_concurrent_bookings = Math.Max(1, dto.max_concurrent_bookings);
            existing.min_booking_minutes = dto.min_booking_minutes;
            existing.max_booking_minutes = dto.max_booking_minutes;
            existing.max_bookings_per_user_per_week = dto.max_bookings_per_user_per_week;
            existing.assigned_professor_id = dto.assigned_professor_id;
            existing.updated_at = DateTime.UtcNow;

            if (existing is Rooms room)
            {
                room.capacity = dto.capacity;
                room.buildingId = TrimOrNull(dto.buildingId);
                room.ParentId = null;
            }
            else if (existing is Equipments eq)
            {
                eq.ParentId = dto.ParentId;
                eq.type = dto.type!.Trim();
                eq.equipment_model = TrimOrNull(dto.equipment_model);
                eq.serial_number = TrimOrNull(dto.serial_number);
                eq.inventory_code = TrimOrNull(dto.inventory_code);
            }

            await context.SaveChangesAsync();
            return await GetResourcesById(existing.Id);
        }

        public async Task<bool> DeleteResource(int id)
        {
            var resource = await context.Resources.FirstOrDefaultAsync(r => r.Id == id && r.deleted_at == null);
            if (resource is null)
            {
                return false;
            }

            var now = DateTime.UtcNow;
            resource.deleted_at = now;
            resource.updated_at = now;
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<ResourcesFullDTO?> SetStatus(int id, Status status, int callerUserId, bool isAdmin)
        {
            var resource = await QueryActiveResources().FirstOrDefaultAsync(r => r.Id == id);
            if (resource is null)
            {
                return null;
            }

            if (!isAdmin && GetEffectiveProfessorId(resource) != callerUserId)
            {
                throw new UnauthorizedAccessException("You can only change the availability of resources assigned to you.");
            }

            if (resource.status != status)
            {
                resource.status = status;
                resource.updated_at = DateTime.UtcNow;
                await context.SaveChangesAsync();
            }

            return MapToFullDTO(resource);
        }

        public async Task<IEnumerable<ResourceBlockDTO>> GetBlocksForResourceAsync(int resourceId)
        {
            var resource = await context.Resources
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == resourceId && r.deleted_at == null);
            if (resource is null)
            {
                return [];
            }

            var targetIds = resource.ParentId.HasValue
                ? new[] { resource.Id, resource.ParentId.Value }
                : new[] { resource.Id };

            var blocks = await context.ResourceBlocks
                .AsNoTracking()
                .Include(b => b.Resource)
                .Include(b => b.CreatedByUser)
                .Where(b => targetIds.Contains(b.ResourceId))
                .OrderBy(b => b.start_time)
                .ToListAsync();

            return blocks.Select(MapBlockDTO);
        }

        public async Task<IEnumerable<ResourceBlockDTO>> GetManagedBlocksAsync(int callerUserId, bool isAdmin, int? resourceId = null)
        {
            var query = context.ResourceBlocks
                .AsNoTracking()
                .Include(b => b.Resource)
                    .ThenInclude(r => r.Parent)
                .Include(b => b.CreatedByUser)
                .Where(b => b.Resource.deleted_at == null);

            if (!isAdmin)
            {
                query = query.Where(b =>
                    b.Resource.assigned_professor_id == callerUserId
                    || (b.Resource.assigned_professor_id == null
                        && b.Resource.Parent != null
                        && b.Resource.Parent.assigned_professor_id == callerUserId));
            }

            if (resourceId.HasValue)
            {
                query = query.Where(b => b.ResourceId == resourceId.Value);
            }

            var blocks = await query.OrderBy(b => b.start_time).ToListAsync();
            return blocks.Select(MapBlockDTO);
        }

        public async Task<ResourceBlockDTO> CreateBlockAsync(int resourceId, CreateResourceBlockDTO dto, int callerUserId, bool isAdmin)
        {
            if (dto.end_time <= dto.start_time)
            {
                throw new ArgumentException("Block end time must be after start time.");
            }

            var resource = await QueryActiveResources().FirstOrDefaultAsync(r => r.Id == resourceId);
            if (resource is null)
            {
                throw new KeyNotFoundException("Resource not found.");
            }

            if (!isAdmin && GetEffectiveProfessorId(resource) != callerUserId)
            {
                throw new UnauthorizedAccessException("You can only block intervals on resources assigned to you.");
            }

            var block = new ResourceBlock
            {
                ResourceId = resourceId,
                CreatedByUserId = callerUserId,
                start_time = dto.start_time,
                end_time = dto.end_time,
                reason = TrimOrNull(dto.reason),
                created_at = DateTime.UtcNow
            };

            context.ResourceBlocks.Add(block);
            await context.SaveChangesAsync();

            var created = await context.ResourceBlocks
                .AsNoTracking()
                .Include(b => b.Resource)
                .Include(b => b.CreatedByUser)
                .FirstAsync(b => b.Id == block.Id);

            return MapBlockDTO(created);
        }

        public async Task<bool> DeleteBlockAsync(int blockId, int callerUserId, bool isAdmin)
        {
            var block = await context.ResourceBlocks
                .Include(b => b.Resource)
                    .ThenInclude(r => r.Parent)
                .FirstOrDefaultAsync(b => b.Id == blockId);

            if (block is null)
            {
                return false;
            }

            if (!isAdmin && GetEffectiveProfessorId(block.Resource) != callerUserId)
            {
                throw new UnauthorizedAccessException("You can only remove blocked intervals on resources assigned to you.");
            }

            context.ResourceBlocks.Remove(block);
            await context.SaveChangesAsync();
            return true;
        }

        private async Task ValidateResourceUpsertAsync(int? currentId, ResourceUpsertDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.resource_name) || dto.resource_name.Trim().Length > 50)
            {
                throw new ArgumentException("Resource name is required and cannot exceed 50 characters.");
            }

            if (dto.min_booking_minutes.HasValue && dto.min_booking_minutes.Value < 1)
            {
                throw new ArgumentException("Minimum booking minutes must be at least 1.");
            }

            if (dto.max_booking_minutes.HasValue && dto.max_booking_minutes.Value < 1)
            {
                throw new ArgumentException("Maximum booking minutes must be at least 1.");
            }

            if (dto.min_booking_minutes.HasValue && dto.max_booking_minutes.HasValue
                && dto.min_booking_minutes.Value > dto.max_booking_minutes.Value)
            {
                throw new ArgumentException("Minimum booking duration cannot exceed maximum booking duration.");
            }

            if (dto.max_bookings_per_user_per_week.HasValue && dto.max_bookings_per_user_per_week.Value < 1)
            {
                throw new ArgumentException("Weekly booking limit must be at least 1.");
            }

            if (dto.is_room)
            {
                if (!dto.capacity.HasValue || dto.capacity.Value < 1)
                {
                    throw new ArgumentException("Room capacity must be at least 1.");
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(dto.type))
                {
                    throw new ArgumentException("Equipment type is required.");
                }

                if (dto.ParentId.HasValue)
                {
                    if (currentId.HasValue && dto.ParentId.Value == currentId.Value)
                    {
                        throw new ArgumentException("A resource cannot be its own parent.");
                    }

                    var parentExists = await context.Rooms
                        .AnyAsync(r => r.Id == dto.ParentId.Value && r.deleted_at == null);
                    if (!parentExists)
                    {
                        throw new ArgumentException($"Parent room {dto.ParentId.Value} does not exist.");
                    }
                }
            }

            if (dto.assigned_professor_id.HasValue)
            {
                var professorExists = await context.Users.AnyAsync(u =>
                    u.Id == dto.assigned_professor_id.Value
                    && u.deleted_at == null
                    && u.role == Role.PROFESSOR);
                if (!professorExists)
                {
                    throw new ArgumentException("Assigned professor must be an active user with the PROFESSOR role.");
                }
            }
        }

        private static string? TrimOrNull(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
