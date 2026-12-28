# Genre discovery

The API loads only data/genres/index.json at startup. The index maps genre names
to JSON filenames. Each file contains an array of Spotify artist IDs and is
read on demand. Artist arrays are not retained between requests.

Inject IGenreDiscoveryRepository from Application.Genres into a service or
handler. Prefer the async method in request handlers.

~~~csharp
var genres = repository.GetGenres();
var artistIds = await repository.GetRandomArtistIdsAsync(
    ["progressive metal", "death metal"], GenreMatch.Any, 20, cancellationToken);
~~~

Any returns artists in at least one requested genre. All returns artists in
every requested genre. Names are matched case-insensitively. Unknown genres
are ignored for Any and produce no results for All. An empty selection returns
no artists. Results are distinct and randomly ordered, up to the positive limit.

Replace the index and its referenced files together and redeploy to refresh
the dataset. The API publishes data/genres/*.json. The original combined
genres.json is excluded from build and publish output.
The existing playlist generation flow remains unchanged.
