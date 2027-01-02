# 0152: A deficit that full production would meet is marked and still counts

- **Status:** Proposed
- **Date:** 2027-01-02
- **Area:** web-coverage
- **Source:** Issue #354
- **Supersedes:** —

## Context

An island can be in deficit for a good although its buildings would make enough at full output. The pages showed that like
a shortage that needs more buildings or a route. The tick carries production and consumption at full output per good
("perfect generation" and "perfect consumption"). Their meaning is assumed, and the recorded samples support it
([`protocol.md`](../protocol.md)). No data says why buildings produce less: a full storage is harmless, missing input or
workforce is not. Consumption also drops when consumers stand still, which a shortage can cause.

Record [0151](0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md) takes a deficit that trade
routes cover out of the error colour and out of `Goods in deficit`.

## Options considered

1. **Mark it, keep it in the count, compare with the higher of both consumptions** (chosen) — the page tells the cases
   apart, and the overviews still lead to a good that may really be short.
2. **Leave it out of the count like a covered deficit** — figure and red rows would agree, but the overviews have no
   marker, so missing input or workforce would disappear from them; decided against by the Product Manager.
3. **Compare with the consumption of the moment only**, as the issue words it — marks 61 more of 1,960 deficits in the
   samples, those that fall short once all consumers work, which is where a reassuring marker misleads.
4. **Keep the error colour beside the marker** — colour and count would agree, but the row would still read as the
   shortage the marker denies.
5. **Name a likely cause or smooth over several ticks** — the data holds no cause, and every other figure of the pages
   is that of the latest tick.

## Decision

A deficit whose production at full output is at least the higher of its consumption of the moment and at full output has a
marker instead of the error colour and stays in `Goods in deficit`. A covered deficit keeps only its coverage marker. The
rules are in [web-coverage](../areas/web-coverage.md).

## Consequences

- `Goods in deficit` can be higher than the number of red rows, and the two markers differ in whether their deficit counts.
- The marker describes one tick: in the samples half of such deficits are gone in the next one, so it comes and goes.
- It promises nothing: the deficit lasts while whatever holds the buildings back lasts.
- Should the game's two values mean something else, the marker is wrong; a recording that shows it reopens this record.
- Production an island could reach is no surplus for other islands; record 0151 is unchanged.
