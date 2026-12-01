using EventManagement.Application.DTOs.Categories;

namespace EventManagement.Application.Interfaces;

public interface IEventCategoryService
{
    Task<IReadOnlyList<EventCategoryDto>> GetCategoriesAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<EventCategoryDto> GetCategoryByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<EventCategoryDto> CreateCategoryAsync(
        CreateEventCategoryDto request,
        CancellationToken cancellationToken = default);

    Task<EventCategoryDto> UpdateCategoryAsync(
        Guid id,
        UpdateEventCategoryDto request,
        CancellationToken cancellationToken = default);

    Task DeleteCategoryAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
