"""Send a single light impulse to the Pico LED-strip test firmware."""

from __future__ import annotations

import argparse
import sys
import time

import serial


DEFAULT_PORT = "COM9"
DEFAULT_DURATION_MS = 900


def main() -> int:
    parser = argparse.ArgumentParser(description="Trigger a Pico WS2812 LED-strip impulse.")
    parser.add_argument("--port", default=DEFAULT_PORT, help="Pico serial port (default: COM9)")
    parser.add_argument(
        "--duration",
        type=int,
        default=DEFAULT_DURATION_MS,
        help="Impulse duration in milliseconds (100..10000; default: 900)",
    )
    args = parser.parse_args()

    duration = min(10_000, max(100, args.duration))
    try:
        with serial.Serial(args.port, baudrate=115_200, timeout=1, write_timeout=1) as connection:
            # Pico USB serial reset/attach may need a moment before its banner.
            time.sleep(0.2)
            connection.reset_input_buffer()
            command = f"PULSE {duration}\n".encode("ascii")
            connection.write(command)
            connection.flush()
            response = connection.readline().decode("utf-8", errors="replace").strip()
    except serial.SerialException as error:
        print(f"Could not open {args.port}: {error}", file=sys.stderr)
        return 1

    if response:
        print(f"Pico: {response}")
    else:
        print("Command sent. No Pico response received; check that pico_main.py is running as main.py.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
