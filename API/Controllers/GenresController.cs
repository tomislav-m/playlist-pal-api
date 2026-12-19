using Application.Playlist;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/genres")]
public class GenresController : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<PlaylistGenre>> Get()
    {
        return Ok(PlaylistGenres.All);
    }
}
