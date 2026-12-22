# Test fixtures

Anonymised recordings of the Anno 117 statistics pipe (recording format version 1, protocol versions 2 and 3), read by
the fixture-based tests of `Censio.Pipe.Tests`. The Product Manager made `long-session.jsonl` (protocol version 2) from
the recordings of issue #17 with the anonymiser of the pull request that added the fixtures; `protocol-3-session.jsonl`
(protocol version 3) was made in the pull request for issue #125 from a recording a user supplied, with the anonymiser
of that pull request; `protocol-3-trade-routes.jsonl` (protocol version 3) was made in the pull request for issue #221
from a second recording the Product Manager supplied, with the anonymiser of that pull request:

```bash
dotnet run --project src/Censio.Anonymiser -c Release -- <recording> <fixture>.jsonl
```

Every name in them is invented (`Island <n>`, `Player <n>`, `Route <n>`, `Folder <n>`), every economic value and
trade-route amount perturbed and every receive time shifted by a random offset; the structure, the game times and the pauses are kept
([`pipe-recording.md`](../../../docs/areas/pipe-recording.md), *Anonymising*). No original recording, original name,
original file name or original time is in the repository, and none may be added: the raw recordings stay with the
Product Manager.

## Fixtures

| Fixture | Variants it shows |
| ------- | ----------------- |
| `long-session.jsonl` | a long session (about 1.5 hours of receive time, 31 ticks with data); islands of three regions (three session GUIDs); an island renamed during the session; a pause of about 18 minutes between two ticks; a session end before the first session start; a session end followed by a new session start of the same figure; ticks without data at the start and at the end |
| `protocol-3-session.jsonl` | protocol version 3; a recording started in the middle of a connection; trade routes and item offers emptied by the anonymiser of its time (each written as its type byte and a count of 0) |
| `protocol-3-trade-routes.jsonl` | protocol version 3; trade routes and item offers decoded and anonymised: invented route and folder names (one route name repeated), perturbed problem, ship, lost-ship counts and goods amounts, the IDs, island keys, owners, flags and GUIDs kept; a recording without a session end |

## Facts the tests assert

`PipeMessageReaderFixturesGiveReadmeFrameCounts` (in `PipeMessageReaderTests`) replays each fixture through the
message reader, `PipeTickAssemblerFixturesGiveReadmeTicksAndEvents` (in `PipeTickAssemblerTests`) through the message
reader and the tick assembler; both expect the facts below and no problem of the file. A new fixture gets a row above,
its facts below and a `DataRow` in both tests.

`long-session.jsonl`:

- 795 lines: the header and 794 frames, all decoded: 1 `Version` (2), 2 session starts, 2 session ends, 789 island
  frames with 21,091 production entries, no error.
- Replayed: `Version`, `RepeatedSessionEnd` (the session end before the first session start), `SessionStart`,
  32 ticks, `SessionEnd`, `SessionStart`, 1 tick, end of stream.
- 33 ticks: 1 closed because the game time changed (the first, without data), 31 by the quiet period, 1 by the end of
  the stream (the last, without data); 2 ticks without data.
- 24 island keys, 1 of them renamed (it carries two names); the figure is `Player 1` in both session starts.

`protocol-3-session.jsonl`:

- 114 lines: the header and 113 frames, all decoded: 1 `Version` (3), 1 session start, 1 session end, 101 island
  frames with 2,752 production entries, 5 trade-route and 4 item-offer frames without routes or offers (each five
  bytes), no error.
- Replayed: `Version`, `RepeatedSessionEnd` (the session end before the session start), `TradeRoutes`, `SessionStart`,
  then 4 times a tick followed by `TradeRoutes`, a last tick, end of stream: 5 ticks and 5 `TradeRoutes` items, each
  without routes (`routes=0 0 0 0 0`); the item-offer frames give no item.
- 5 ticks: 1 closed because the game time changed, 3 by the quiet period, 1 by the end of the stream; 1 tick without
  data.
- 25 island keys, none renamed; the figure is `Player 1`.

`protocol-3-trade-routes.jsonl`:

- 326 lines: the header and 325 frames, all decoded: 1 `Version` (3), 1 session start, no session end, 300 island frames
  with 7,679 production entries, 11 trade-route and 12 item-offer frames, no error.
- Replayed: `Version`, `SessionStart`, then 11 times a tick followed by `TradeRoutes`, a last tick, end of stream: 12
  ticks and 11 `TradeRoutes` items with 57 routes each (`routes=57 … 57`); the item-offer frames give no item; the same
  ticks, close reasons and session events as a replay of its original.
- 12 ticks: 1 closed because the game time changed, 10 by the quiet period, 1 by the end of the stream; 1 tick without
  data.
- 25 island keys, none renamed; the figure is `Player 1`.
- Shown by the file but not asserted: each trade-route frame holds 56 route names (the server tests below assert them
  for the last frame only) and 9 folders, its routes have 2 to 4 stations of 1 to 5 goods, and it is 7,409 bytes;
  each item-offer frame holds 7 traders with 6 items each, 229 bytes; the lost-ship count never above the ship count,
  no negative goods amount; the 11 trade-route frames, byte-identical in the original, differ here because every frame
  draws its amounts afresh.

`protocol-3-trade-routes.jsonl`, direction of the loading flag (`PipeMessageReaderFixtureConfirmsLoadingDirection`, in
`PipeMessageReaderTests`): the last trade-route frame against the latest island frame of each island, the delta rounded
to two decimals.

- Of the 76 distinct pairs of island and good that a route unloads, 70 have a negative delta there, 2 a positive one,
  2 zero and 2 no entry.
- Of the 69 pairs that a route loads, 3 are negative, 55 positive, 10 zero and 1 has no entry.
- Every good unloaded at a station is loaded at another station of the same route.

`protocol-3-trade-routes.jsonl`, deliveries of goods in deficit (`ProfileViewBuilderFixtureDeliveriesMatchFacts`, in
`Censio.Server.Tests`): the last trade-route frame against the islands of the last tick.

- Of the 165 goods in deficit (island and good), 95 are delivered by no route, 66 by one and 4 by two; a route delivers a
  good to an island when it unloads it at a station there.
- Every delivering route loads the good at another island.

`long-session.jsonl` is also linked into `Censio.Server.Tests` (as `Fixtures/Pipe/long-session.jsonl`). The
`PageReaderFixture…` tests (in `PageReaderTests`) replay it through `PipeReplayStream`, `PipeTickAssembler` and
`ContractMessageConverter.ToTick` into a real `ServerState` and assert, without a catalog and up to the last tick with
data: three regions, the session GUIDs 3245, 6627 and 149679 with 13, 9 and 2 islands, each island under the name of
the latest tick that carries it (the renamed island (6627, 10, 1) included), and each island's goods as in its latest
tick; after the final empty tick the 24 islands stay listed without values; with a catalog whose region entries give
two session GUIDs one region GUID, the two form one region. A change to the fixture is checked against these facts
too.

The `IngestEndpointReplaySent…` tests (except the `IngestEndpointReplaySentTradeRoutesFixture…` ones, below) and
`IngestEndpointSecondReplayCreatesSecondProfile` (in `IngestEndpointTests`) replay the same linked file through
`PipeReplayRunner` and `ReplaySender` into the server's real ingest endpoint (over `TestServerReplayConnector`) and
assert the facts above for the replay's profile: the three regions with their islands, the 24 islands without values
after the final tick, the replay ending with `<n> ticks sent, 0 refused` where `<n>` is the number of the fixture's
ticks with at least one island, computed by the test from its own replay of the file, a notice to the server state's
followers for the profile and each sent tick, and a second profile for a second replay.

`protocol-3-trade-routes.jsonl` is linked into `Censio.Server.Tests` too (as
`Fixtures/Pipe/protocol-3-trade-routes.jsonl`). The `IngestEndpointReplaySentTradeRoutesFixture…` tests (in
`IngestEndpointTests`) replay it through `PipeReplayRunner` and `ReplaySender` into the server's real ingest endpoint
(over `TestServerReplayConnector`) and assert: the profile's latest trade routes are the 57 routes of the file's last
trade-route frame (56 route names, the repeated one as two routes), in order with every value, under that frame's
recorded stamp; and the replay ends with `<n> ticks sent, 0 refused` where `<n>` is the number of the fixture's ticks
with at least one island, computed by the test from its own replay of the file, so the trade routes count in neither
number. `TradeRoutesFixtureReplayListsLastFrameRoutes` (in `TradeRoutesTests`) replays it through `PipeReplayStream` and
`PipeTickAssembler`, stores its ticks and trade routes in a real `ServerState` and asserts that the trade-routes page
lists the 57 routes of the last frame, one row each, under that frame's receive time. A change to the fixture is checked
against these facts too.

The pause is shown by the file but not asserted.

## Deny-list check

`FixtureDenyListTests` check the fixtures with `FixtureDenyList`:

- `FixtureDenyListFixturesHaveInventedNames` always runs: every non-empty island name of every fixture is
  `Island <n>`, every figure name `Player <n>`, every route name `Route <n>` and every folder name `Folder <n>`, `n` from
  1 without leading zeros.
- `FixtureDenyListFixturesAgainstLocalDenyList` runs only when the environment variable `CENSIO_FIXTURE_DENY_LIST` holds
  the path of the local deny list; without it the test is reported inconclusive, not passed.
- `FixtureDenyListOriginalTradeFramesDecodeToTheirEnd` runs under the same variable: every trade-route and item-offer
  frame of the original of `protocol-3-trade-routes.jsonl` must decode, end exactly at the frame's end and hold no
  U+FFFD in a route or folder name; a failing frame is reported by its line, route and field only.

The deny list is a UTF-8 text file kept outside the repository (as `censio-fixture-deny-list.txt`); it is never
committed. Its lines:

- `deny <name>`: a name that may not occur. Everything after `deny ` is the name; it is matched against every
  non-empty name of the fixtures ignoring case, so an invented name equal to a denied one fails too.
- `original <fixture file name> <path>`: the original recording of a fixture; the path is absolute or relative to the
  deny list's folder. Every fixture needs one.
- Empty lines and lines starting with `#` are skipped; any other line fails the check.

With an `original` line, the fixture and its original are walked line by line, and every non-zero, finite economic
value of the original (generation, consumption, delta, perfect generation, perfect consumption, maintenance, income,
profit, summed and average productivity, and each workforce amount by GUID after the reader's merge) must differ from
the value at the same line, entry and field of the fixture; so must every non-zero problem, ship and lost-ship count of
a route and every goods amount above 0, at the same line, route, station and good (a negative goods amount is kept by
the anonymiser and not compared). A missing or unreadable original fails and names the
fixture. The report holds counts, fixture names, line numbers and field names only, never a name, a value or a path.
