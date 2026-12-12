# Development notes

## Data flow

- `HidReader` opens one shared read handle per matching profile. A blocking read runs on each background thread. Discovery retries once per second while a device is absent. A device path stays inside the reader.
- `GuitarProfile` checks report size and ID before decoding a sample. The Bluetooth profile uses the first gamepad collection. Sibling collections are ignored.
- `Session` timestamps samples on a monotonic clock and serializes state changes. The UI works on snapshots after the lock is released. The clock can be supplied by a test.
- `Instrument` counts rising edges. A held fret survives a reset without producing a second press. Reconnection releases the previous state and preserves earlier counts.
- `SignalWindow` stores arrival times for the last 20 seconds. Its 100 buckets cover 200 ms each. The 50 ms threshold is a visual aid. Silence at either boundary is included, starting when the first handle opens.
- `MainWindow` refreshes the active controls separately from input collection. Minimizing the window suspends painting. The timed run still ends at its original deadline.

## Adding a controller

1. Identify the vendor, product and gamepad collection. Limit discovery to that interface.
2. Check the idle report and compare one physical control at a time, including press and release. Verify the packet length, ID, hat neutral value and any axes.
3. Add a decoder and construct synthetic test packets. Cover truncated data, held notes, simultaneous frets, both strum directions and disconnects.
4. Confirm a physical run and document which controls were actually observed. Keep raw captures and device instance paths out of the repository.

## Release check

Build from a clean checkout. Run the test executable. Copy only `GuitarCheck.exe` to an empty directory and start it there.

- Check both languages with no controller attached.
- Connect each profile, then both. Compare five upstrokes and five downstrokes with the counters.
- Start a test, unplug a receiver and reconnect it. Confirm that the test retains counts and the disconnected interval.
- Minimize for more than 20 seconds. Confirm that the result is frozen on return.
- Inspect the report before copying. Confirm its contents match the displayed values.

| Key | Action |
| --- | --- |
| 1 / 2 | Select a guitar |
| T | Start or cancel a test |
| B | Review the report |
| R | Reset and return to live mode |
| Esc | Leave the test or results |
| L | Change language |
| F1 | Open the guide |
