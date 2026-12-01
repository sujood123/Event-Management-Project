using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Categories;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class EventCategoryService : IEventCategoryService
{
    private readonly ApplicationDbContext _dbContext;

    public EventCategoryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<EventCategoryDto>> GetCategoriesAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.EventCategories.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new EventCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                EventCount = c.Events.Count,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<EventCategoryDto> GetCategoryByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.EventCategories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new EventCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                EventCount = c.Events.Count,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return category ?? throw new NotFoundException($"Event category '{id}' was not found.");
    }

    public async Task<EventCategoryDto> CreateCategoryAsync(
        CreateEventCategoryDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var exists = await _dbContext.EventCategories
            .AnyAsync(c => c.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

        if (exists)
        {
            throw new ConflictException($"Category '{normalizedName}' already exists.");
        }

        var entity = new EventCategory
        {
            Name = normalizedName,
            Description = request.Description?.Trim(),
            IsActive = true
        };

        _dbContext.EventCategories.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new EventCategoryDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            IsActive = entity.IsActive,
            EventCount = 0,
            CreatedAt = entity.CreatedAt
        };
    }

    public async Task<EventCategoryDto> UpdateCategoryAsync(
        Guid id,
        UpdateEventCategoryDto request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.EventCategories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Event category '{id}' was not found.");

        var normalizedName = request.Name.Trim();
        var duplicate = await _dbContext.EventCategories
            .AnyAsync(c => c.Id != id && c.Name.ToLower() == normalizedName.ToLower(), cancellationToken);

        if (duplicate)
        {
            throw new ConflictException($"Another category named '{normalizedName}' already exists.");
        }

        entity.Name = normalizedName;
        entity.Description = request.Description?.Trim();
        entity.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var eventCount = await _dbContext.Events.CountAsync(e => e.CategoryId == id, cancellationToken);
        return new EventCategoryDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            IsActive = entity.IsActive,
            EventCount = eventCount,
            CreatedAt = entity.CreatedAt
        };
    }

    public async Task DeleteCategoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.EventCategories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Event category '{id}' was not found.");

        var hasEvents = await _dbContext.Events.AnyAsync(e => e.CategoryId == id, cancellationToken);
        if (hasEvents)
        {
            throw new ConflictException(
                "Cannot delete a category that is assigned to existing events. Deactivate it instead.");
        }

        _dbContext.EventCategories.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
