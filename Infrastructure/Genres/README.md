# Genre discovery

The API loads only data/genres/index.json at startup. The index maps genre names
to JSON filenames. Each file is read on demand and is not retained between requests.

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
no artists. Results are distinct, sampled without replacement, up to the positive limit.

Files may contain legacy Spotify ID strings or objects such as
`[{"id":"0123456789ABCDEFGHIJKL","votes":8}]`. Object entries use the
highest vote count across the requested matching genres. Sampling weights are
the square root of one plus the vote count. ID-only entries have weight one.
Genre votes measure community agreement about a genre and are an imperfect
proxy for artist recognition. They do not measure Spotify popularity.

To generate weighted files, follow the export instructions in
Tools/MusicBrainzImporter/README.md. Replace the index and its referenced files
together and redeploy to refresh the dataset. The API publishes
data/genres/*.json. Existing ID-only files remain supported.
