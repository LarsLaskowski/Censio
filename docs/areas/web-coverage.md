# Web coverage and deficit markers

## Scope

The markers of a deficit on an island. The coverage by trade routes: when the surplus of other islands meets a good's
deficit, which pages mark it, what the counts leave out, how the pages follow it, and its limits and measured cost. The
marker of a deficit that the island's own production would meet at full output. Users of the web application rely on it.

## Behavior

### Terms

- An island is **in deficit** for a good when its delta, rounded to two decimals as the pages show it, is below 0, and has
  a **surplus** when it is above 0. A delta that rounds to `0.00`, a delta without a value and the product GUID 0 are
  neither.
- An island that lists a good several times needs the sum of its rows in deficit and has a surplus, the sum of its rows,
  only when no row is in deficit.
- A route **counts** when it has at least one ship that is not lost: its ships are above 0 and above its lost ships. A
  route with problems, or with some ships lost, counts. That `ships` includes the lost ships is an assumption; the game's
  data confirms only that the lost ships never exceed the ships ([`protocol.md`](../protocol.md)).
- An island is **known** when the profile's island list or its latest tick holds it, also with an empty name.
- An island **supplies** another with a good when a counting route loads the good at a station on the first and unloads it
  at a station on the second, directly or over any number of stopovers, where the good is unloaded and loaded again.
  Suppliers in other regions and sessions count. A station on an unknown island passes nothing on. A known island the
  latest tick has no values for has neither surplus nor deficit, but can be a stopover.

### The rule

- A deficit is **covered** when the surplus of its suppliers meets it in full, each unit of surplus used once, whichever
  way the surplus is split among the islands that draw on it, as long as the split delivers as much as possible in total
  ([record 0151](../decisions/0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md)). A surplus
  equal to the need covers it; nothing limits what a route carries.
- So two islands of -2.00 each that share one surplus of 3.00 are both uncovered, and with 4.00 both are covered. An
  island that a second supplier can relieve counts so. A stopover with a deficit of its own draws on the same surplus.
- The order of routes, stations and islands changes nothing, and loops, a route that loads and unloads at one island and a
  station named twice count no surplus twice.
- A good for which an island's need or surplus passes 10,000,000,000 per minute is not judged: its deficits stay
  deficits.
- The trade routes last received decide, whatever their age. Without trade routes, or with a set that carries no good,
  nothing is covered.
- The comparison is production against consumption of the latest tick. The data carries no amounts, capacity or travel
  time, so a covered deficit does not say that the ships carry enough.

### Sufficient at full production

- A deficit (delta rounded to two decimals below 0) is **sufficient at full production** when the production at full
  output ("perfect generation") is above 0 and at least the higher of the consumption of the moment and the consumption
  at full output ("perfect consumption"), all rounded to two decimals as the pages show figures
  ([record 0152](../decisions/0152-deficit-met-at-full-production-is-marked-and-still-counts.md)). Equal is enough,
  0.01 less is not. The meaning of the two values at full output is assumed ([`protocol.md`](../protocol.md)).
- Without a consumption at full output, the consumption of the moment alone decides. A missing consumption or a missing
  production at full output gives no marker, and so does a production at full output that rounds to `0.00`, as that of
  a good without buildings. A production of the moment of 0.00 does not prevent the marker.
- Each row is judged by its own figures, also where an island lists a good several times. Trade routes play no part, so
  the marker shows without them, and data stored earlier is judged too.
- The marker is `Sufficient at full production` / `Bei voller Produktion ausreichend`. It names no cause: the data holds
  neither storage levels nor missing input or workforce, and it does not promise that the deficit ends.
- A covered deficit shows the coverage marker alone.
- A marked deficit stays in `Goods in deficit`: since the cause is unknown, leaving it out could hide a real shortage,
  so the count can be higher than the number of red rows.
- The marker describes the latest tick and can come and go from one tick to the next.

### What the pages show

- On the island page and in a good's result of the goods search, a row in deficit of a covered good shows its delta in the
  text colour instead of the `Error` colour, and below it in the same cell `Covered by trade route` / `Durch Handelsroute
  gedeckt`, which wraps in a narrow column. Every row in deficit of a repeated good has it.
- A row that is sufficient at full production and not covered shows its delta and its marker the same way. A deficit
  with neither marker is red. The sum and total rows of the goods search have no marker.
- `Goods in deficit` on the start page, the region overview and the island list leaves covered deficits out
  ([`web-pages.md`](web-pages.md), *Key figures*).
- `Delivered by` of the island page is filled also for a marked deficit, with `No route` where no route delivers ([`web-trade-routes.md`](web-trade-routes.md)).
- The goods balance ignores coverage ([`web-balance.md`](web-balance.md)). The island's overview chart counts every
  negative delta, since no past routes are stored; its line is named `Goods with negative delta`
  ([`web-charts.md`](web-charts.md)).

### Live updates

- The start page, the region overview, the island list, the island page and a good's result in the goods search follow a
  new tick and a new trade-routes message of their profile without a reload, the markers included. The goods search's list follows no
  trade-routes message.

## Limits and errors

- The coverage is derived only for the pages above. The derivation of a held profile state is shared by all tabs: the first
  page that needs it derives it and the others wait. It is released with the state. A profile that is not held is derived
  at each read, inside the one gated read ([`web-pages.md`](web-pages.md), *Reads and memory*).
- Accepted risk: anyone who reaches the port can cause one derivation with each load of a profile that is not held, and
  other such reads wait for it. Restricting who reaches the port is the remedy ([`SECURITY.md`](../../SECURITY.md)).
- Nothing is logged, and no user sees an error for a route or island the rule leaves out.

### Measurements

.NET 11, Release, median of 10 runs, throwaway tests outside the repository. The ceiling for one derivation is 1 second,
and 16 MiB kept by its result. Measured at the contract's bounds ([`contract.md`](contract.md), *Bounds*) with six sets:
the bound set of [`web-trade-routes.md`](web-trade-routes.md) with a tick of 256 islands of 2,048 entries; one good over a
chain of 52,428 islands; as many goods as the bounds allow, each with 128 suppliers and 128 consumers; 303 goods with
nested reachability; 303 goods with a shortage spreading from island to island; and the chain for two goods with 255
suppliers each.

| Derivation, worst of the six sets | Measured |
| --------------------------------- | -------- |
| Time, server garbage collection | 390.7 ms |
| Time, workstation garbage collection | 456.2 ms |
| Memory kept by the result | at most 4.18 MiB |

One page read on the first set, through the page reader without the database read, on 4 CPUs, median of 10:

| Page | Read without coverage | First read of a state |
| ---- | --------------------- | --------------------- |
| Start page, region overview, island list (the same read) | 31 to 49 ms | 206 to 253 ms |
| Island page | 37 to 40 ms | 236 to 269 ms |
| A good's result | 58 to 69 ms | 255 to 302 ms |

Coverage so adds about 200 ms to the first read of a held state and to every read of a profile that is not held; the next
read of a held state takes 33 to 63 ms. The held state keeps 0.02 to 0.05 MiB for it. One derivation allocates about 243
MiB of short-lived memory, which the ceiling does not cover.

## Related decisions

- [`decisions/0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md`](../decisions/0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md) — covered only when every split that delivers the most meets the need.
- [`decisions/0152-deficit-met-at-full-production-is-marked-and-still-counts.md`](../decisions/0152-deficit-met-at-full-production-is-marked-and-still-counts.md) — sufficient at full production is marked and still counts.

## Not here

- Which routes stop at an island and deliver or take a good: [`web-trade-routes.md`](web-trade-routes.md).
- The pages' frame, number formats, live-update mechanics and reads: [`web-pages.md`](web-pages.md).
- Whether the ships carry enough, the chain of islands behind a delivery, and coverage in the history: not offered.
