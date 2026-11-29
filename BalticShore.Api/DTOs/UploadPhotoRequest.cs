using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BalticShore.Api.DTOs;

public class UploadPhotoRequest
{
    [Required]
    public IFormFile? File { get; set; }
}