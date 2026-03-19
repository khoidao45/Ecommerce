using Ecommerce.DTOs.Auth;
using Ecommerce.DTOs.Common;
using Ecommerce.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Ecommerce.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(ResponseDto<UserDto>), 200)]
    public async Task<ActionResult<ResponseDto<UserDto>>> Register([FromBody] RegisterRequestDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<UserDto>.Failure("Invalid request"));
        var result = await _authService.RegisterAsync(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("verify-email")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<string>.Failure("Invalid request"));
        var result = await _authService.VerifyEmailAsync(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ResponseDto<LoginResponseDto>), 200)]
    public async Task<ActionResult<ResponseDto<LoginResponseDto>>> Login([FromBody] LoginRequestDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<LoginResponseDto>.Failure("Invalid request"));
        var result = await _authService.LoginAsync(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> RefreshToken([FromBody] string refreshToken)
    {
        var result = await _authService.RefreshTokenAsync(refreshToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(ResponseDto<string>.Failure("Unauthorized"));
        }

        var result = await _authService.LogoutAsync(userId);
        return Ok(result);
    }

    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<string>.Failure("Invalid request"));
        var result = await _authService.ForgotPasswordAsync(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<string>.Failure("Invalid request"));
        var result = await _authService.ResetPasswordAsync(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("resend-otp")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> ResendOtp([FromBody] string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return BadRequest(ResponseDto<string>.Failure("Email is required"));
        var result = await _authService.ResendOtpAsync(email);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}

