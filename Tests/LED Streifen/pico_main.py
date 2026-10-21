"""Raspberry Pi Pico firmware for the BTF-LIGHTING WS2815 LED strip.

Copy this file onto the Pico as ``main.py``.  It listens on the Pico USB
serial connection for short text commands from ``led_impulse.py``.
"""

import array
import sys
import time
import uselect

import rp2
from machine import Pin


# --- Hardware configuration -------------------------------------------------
# The BTF-LIGHTING WS2815 strip uses 12 V power, but accepts WS2812-compatible
# serial data. GP0 feeds DI; GP1 feeds the WS2815 backup input BI with the same
# signal. Do not connect the strip's 12 V line to the Pico.
LED_DATA_PINS = (0, 1)
LED_COUNT = 150

# Brightness is deliberately capped for the first hardware test.  This avoids
# unexpectedly drawing the full current of a larger strip.
TEST_BRIGHTNESS = 32  # 0..255
DEFAULT_PULSE_MS = 900


@rp2.asm_pio(
    sideset_init=rp2.PIO.OUT_LOW,
    out_shiftdir=rp2.PIO.SHIFT_LEFT,
    autopull=True,
    pull_thresh=24,
)
def _ws2812_program():
    wrap_target()
    label("bit")
    out(x, 1).side(0)[2]
    jmp(not_x, "zero").side(1)[1]
    jmp("bit").side(1)[4]
    label("zero")
    nop().side(0)[4]
    wrap()


_state_machines = []
for state_machine_id, data_pin in enumerate(LED_DATA_PINS):
    state_machine = rp2.StateMachine(
        state_machine_id,
        _ws2812_program,
        freq=8_000_000,
        sideset_base=Pin(data_pin),
    )
    state_machine.active(1)
    _state_machines.append(state_machine)


def _pack_grb(red, green, blue):
    """Return one WS2812 word in GRB byte order."""
    return (green << 24) | (red << 16) | (blue << 8)


def _show(pixels):
    for state_machine in _state_machines:
        state_machine.put(pixels, 8)
    time.sleep_ms(10)


def clear():
    _show(array.array("I", [0 for _ in range(LED_COUNT)]))


def send_impulse(duration_ms=DEFAULT_PULSE_MS):
    """Move one cyan impulse through the strip and leave it switched off."""
    duration_ms = max(100, min(int(duration_ms), 10_000))
    step_ms = max(8, duration_ms // max(LED_COUNT, 1))

    for index in range(LED_COUNT):
        pixels = array.array("I", [0 for _ in range(LED_COUNT)])
        # A short trail makes the impulse easier to spot without using much
        # current.  The leading pixel is bright cyan.
        pixels[index] = _pack_grb(0, TEST_BRIGHTNESS, TEST_BRIGHTNESS)
        if index > 0:
            pixels[index - 1] = _pack_grb(0, TEST_BRIGHTNESS // 3, TEST_BRIGHTNESS // 3)
        _show(pixels)
        time.sleep_ms(step_ms)

    clear()


def handle_command(line):
    command = line.strip().upper()
    if command == "OFF":
        clear()
        print("OK OFF")
        return

    if command == "PULSE":
        send_impulse()
        print("OK PULSE")
        return

    if command.startswith("PULSE "):
        try:
            send_impulse(command.split(maxsplit=1)[1])
            print("OK PULSE")
        except ValueError:
            print("ERROR duration must be a whole number in milliseconds")
        return

    print("ERROR commands: PULSE [milliseconds], OFF")


poll = uselect.poll()
poll.register(sys.stdin, uselect.POLLIN)
clear()
print("READY WS2815 pins={} pixels={}".format(LED_DATA_PINS, LED_COUNT))

while True:
    if poll.poll(25):
        handle_command(sys.stdin.readline())
