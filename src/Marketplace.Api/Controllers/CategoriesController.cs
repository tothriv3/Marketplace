using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ICatalogService _catalog;
    public CategoriesController(ICatalogService catalog) => _catalog = catalog;

    [HttpGet]
    public Task<List<CategoryDto>> Get() => _catalog.GetCategoriesAsync();

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public Task<CategoryDto> Create(CategorySaveRequest request) => _catalog.CreateCategoryAsync(request);

    [HttpPut("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public Task<CategoryDto> Update(int id, CategorySaveRequest request) => _catalog.UpdateCategoryAsync(id, request);
}
