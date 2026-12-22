# Live buffer

## Scope

The Companion's buffer of waiting live messages: folder and files, order and resend, limits, start, unreadable files,
messages of an earlier contract version, menu line and dropped messages. The player relies on it: what was taken while the
server could not be reached arrives later, within the bounds. How messages are sent on a connection is in
[`live-sending.md`](live-sending.md).

## Behavior

### What is buffered

- Every message of [`live-sending.md`](live-sending.md), *What is sent*, except `status`: ticks, trade-routes items and session events.
  Taking one from the pipe never waits for the server or the disk: the Companion stamps it with the time it took it and
  a background writer writes it to its own file. The same holds in local mode ([`local-mode.md`](local-mode.md)) and when
  a connection is never accepted, and a start without live sending (no `mode`, an invalid server setting, `--replay`, an
  invalid command line) neither reads, sends, changes nor removes the buffer and shows no `Buffer:` line.

### Folder and files

- The folder is `%LOCALAPPDATA%\Censio\Buffer`, fixed like the log, cache and recordings folders,
  never a path of the settings file or of received data (record 0105). It is created when live sending starts and kept
  when the Companion is removed; every Windows user has their own. A message is one file `<sequence>.msg`, the sequence in
  19 decimal digits (`0000000000000000042.msg`): written as `<sequence>.tmp`, flushed to disk and then renamed, so a
  finished file is never partly written. The file is a header of 68 bytes (`CNSB`, format version 1, the time taken, the
  identity, the length of the JSON and a SHA-256 of those fields and the JSON), then the JSON exactly as it was taken;
  what is sent is that JSON, except for a message of an earlier contract version (*Messages of an earlier contract version*). A file or folder of another name is left alone; a link with a buffer name is
  deleted as a link, never followed or opened, and counted as unreadable.

### Order and resend

- One message is in flight: the next is sent after the previous one's acknowledgement, which the
  Companion waits for at most 30 seconds. After each `helloAccepted` the buffer is sent oldest first, before messages
  taken later, each message's file deleted once it is acknowledged. The message in flight at a lost connection, at
  `Exit` or at a crash is sent first with the same identity, which a server that stored it acknowledges without storing
  it again ([`ingest.md`](ingest.md), *Messages after the hello*). An acknowledgement with a refusal removes its message;
  it is not resent and `Server refused a live message: <kind>` is logged.

### Limits

- `bufferHours` (default 24) and `bufferMegabytes` (default 100; a megabyte is 1,048,576 bytes of written
  JSON, the headers not counted) bound the waiting messages, whichever is reached first; the oldest is removed and counted
  first. The age is the time since the Companion took the message by the PC's clock, a clock set back keeps messages
  longer, one set forward drops them earlier. No message older than the age limit is sent: it is checked when a message is
  taken, at the start and before each send. The newest message always stays, so one larger than the size limit is still
  sent, and the one in flight is not removed. The JSON therefore exceeds the size limit at most by the newest message and
  the one in flight, and the files add 68 bytes each plus at most one `.tmp` file being written. The history shows a gap
  for a dropped tick, never zeros ([`contract.md`](contract.md); record 0031); the charts break where more than 15 minutes
  pass without a point ([`web-charts.md`](web-charts.md)).

### Start

- Reading the folder runs in the background, so the tray icon, the menu and the pipe do not wait for it.
  Messages taken meanwhile come after the stored ones. Only the header and length of a file are checked then, and its
  hash when it is sent. The Companion holds an index of about 64 bytes per stored message (about 320 KB for 168 hours of
  ticks every two minutes) and no stored JSON: a message is read from its file when it is sent. At most 16 MiB of messages
  that wait for their write are in memory, the oldest beyond that dropped. `Live buffer holds <n> messages from an earlier
  run` is logged for n > 0, after the age limit was applied.

### Messages of an earlier contract version

- A buffered message is read by the contract reader when it is taken for sending. A tick, session start or session end of
  contract version 3 is raised to version 4: it is sent as the buffered JSON with the version number alone replaced (the
  only difference between the two versions for these types, [`contract.md`](contract.md), *Versions and the frozen
  form*), with the same identity. The file is not rewritten. A raised message then follows every rule of a new one,
  the profile rules included ([`live-sending.md`](live-sending.md), *Profiles on the connection*): one of a deleted
  profile is dropped, one of a merged profile is sent under the identity the merge gives, one of another profile after the
  switch to it.
- Every other entry is dropped and counted: any other message of version 3 (a trade-routes message even without
  stations), a message of any other version and an entry the contract reader refuses. It is not sent and does not hold
  back the messages behind it. This is a rule of its own, apart from *Unreadable files*, which is about the header, length
  and hash of a file. A later contract version decides again which messages can be raised (record 0136).

### Menu line and dropped messages

- **Menu line.** `Buffer: <n> waiting` below the `Server:` line, greyed, in every mode that sends live data; n counts the
  messages that wait, the one in flight included. `, <d> dropped` follows once this run dropped messages and `, not saved
  to disk` for a buffer that is memory only; the digits carry no separator.
- **Dropped messages.** The number is logged as `Live messages dropped: <n>` once at the next acknowledgement after a
  drop, and, when none follows, when live sending ends: at a final refusal, a stopped local server or `Exit` (where the
  Companion waits at most 250 ms, so the line may be missing). An entry dropped when it is taken for sending
  (*Messages of an earlier contract version*, or a deleted profile) is logged in that line at once.
- **Final refusals and a hosted server that does not run.** The buffer keeps taking messages within its limits until
  `Exit`; the next start with the setting or the server fixed sends them.
- **Exit.** The written files stay, the message in flight included. A message that still waits for its write is lost,
  and a `.tmp` file left behind is deleted at the next start. An unacknowledged message may or may not be stored.
- **Another server.** The buffer is sent to the server of the start that sends it; see *Privacy*.

## Limits and errors

### Unreadable files

- A file whose header, length or hash is wrong, whose identity differs from the index, that grew,
  shrank or vanished after the start, or a link, is deleted, counted as dropped and logged as `Live buffer entries
  unreadable: <n>; discarded`: once with the count at the start, and with 1 for each file found when it is sent. The
  others are sent in order. A `.tmp` file of an earlier run is deleted and counted as dropped. A name with a sequence
  from 10^18 is foreign.

### A buffer that cannot be written

- When the folder cannot be created or read, or a file cannot be written or renamed
  (disk full, access denied, a file of that name), the buffer is memory only for the rest of the run: what is on disk is
  still sent first, later messages wait in memory, at most 64 messages and 16,777,216 bytes, the oldest dropped and
  counted, and `Live buffer cannot be written; waiting messages are kept in memory until Exit` is logged once.

### Accepted risks

- A power cut may tear the file being written, which is then discarded and counted; a clock change moves
  the age limit (*Limits*); a writer of the player's folder can change or delete files, which ends as an unreadable file; an
  outage beyond the limits and a message still waiting for its write at `Exit` lose messages. Two Windows sessions of one
  user run two Companions with one folder and may disturb each other's writes, which then ends as a buffer that cannot be
  written or an unreadable file.

## Related decisions

- [`decisions/0031-bounded-local-tick-buffer-gaps-accepted.md`](../decisions/0031-bounded-local-tick-buffer-gaps-accepted.md) — a bounded buffer, gaps accepted.
- [`decisions/0105-unsent-live-messages-kept-one-file-each-in-a-fixed-buffer-folder.md`](../decisions/0105-unsent-live-messages-kept-one-file-each-in-a-fixed-buffer-folder.md) — one file per message in a fixed folder.
- [`decisions/0106-buffer-limits-are-settings-keys-in-hours-and-megabytes.md`](../decisions/0106-buffer-limits-are-settings-keys-in-hours-and-megabytes.md) — the limits are settings keys in hours and megabytes.
- [`decisions/0136-buffered-messages-of-contract-version-3-raised-when-sent.md`](../decisions/0136-buffered-messages-of-contract-version-3-raised-when-sent.md) — messages of version 3 are raised when they are sent.

## Not here

- The connection, hello, profiles, catalog upload, log lines and privacy: [`live-sending.md`](live-sending.md).
- The messages and their reader: [`contract.md`](contract.md).
- The settings keys `bufferHours` and `bufferMegabytes`: [`live-sending.md`](live-sending.md), *Switching on*, and [`companion-settings.md`](companion-settings.md).
- The code: `LiveBuffer`, `LiveBufferFile` and `LiveBufferUpgrade` in `src/Censio.Companion.Core`.
