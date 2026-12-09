using System.Security.Claims;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public sealed class CartController(ICartService service) : ControllerBase
{
    [HttpPost("items/{productId:int}")]
    public async Task<ActionResult<CartResponse>> AddItem(
        int productId,
        CartItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await service.AddItemAsync(userId, productId, request.Quantity, cancellationToken));
    }

    [HttpGet]
    public async Task<ActionResult<CartResponse>> GetCart(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await service.GetCartAsync(userId, cancellationToken));
    }

    [HttpPut("items/{cartItemId:int}")]
    public async Task<ActionResult<CartResponse>> UpdateItemQuantity(
        int cartItemId,
        CartItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await service.UpdateItemQuantityAsync(
            userId,
            cartItemId,
            request.Quantity,
            cancellationToken));
    }

    [HttpDelete("items/{cartItemId:int}")]
    public async Task<IActionResult> RemoveItem(int cartItemId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        await service.RemoveItemAsync(userId, cartItemId, cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
}
