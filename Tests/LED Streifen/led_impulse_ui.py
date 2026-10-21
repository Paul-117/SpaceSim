"""Standalone pygame UI for the Pico WS2815 LED-strip impulse test."""

from __future__ import annotations

import queue
import threading
import time

import pygame
import serial
from serial.tools import list_ports


WIDTH = 720
HEIGHT = 430
DEFAULT_PORT = "COM9"
BACKGROUND = (12, 18, 29)
PANEL = (23, 34, 51)
PANEL_HOVER = (32, 48, 71)
TEXT = (222, 233, 245)
MUTED = (151, 174, 196)
CYAN = (91, 215, 251)
GREEN = (100, 226, 159)
RED = (255, 121, 121)


class LedImpulseApp:
    def __init__(self) -> None:
        pygame.init()
        self.screen = pygame.display.set_mode((WIDTH, HEIGHT))
        pygame.display.set_caption("LED-Streifen-Tester")
        self.clock = pygame.time.Clock()
        self.title_font = pygame.font.SysFont("segoeui", 25, bold=True)
        self.font = pygame.font.SysFont("segoeui", 17)
        self.small_font = pygame.font.SysFont("segoeui", 14)
        self.running = True
        self.ports: list[str] = []
        self.port_index = 0
        self.duration_ms = 900
        self.status = "Bereit - Pico ueber COM9 verbinden."
        self.status_color = MUTED
        self.messages: queue.Queue[tuple[bool, str]] = queue.Queue()
        self.refresh_ports()

    @property
    def current_port(self) -> str:
        return self.ports[self.port_index] if self.ports else DEFAULT_PORT

    def refresh_ports(self) -> None:
        available = [port.device for port in list_ports.comports()]
        if DEFAULT_PORT not in available:
            available.insert(0, DEFAULT_PORT)
        self.ports = available or [DEFAULT_PORT]
        self.port_index = min(self.port_index, len(self.ports) - 1)
        self.set_status("Verfuegbare Ports aktualisiert.", False)

    def set_status(self, message: str, is_error: bool) -> None:
        self.status = message
        self.status_color = RED if is_error else GREEN

    def send_command(self, command: str) -> None:
        self.set_status(f"Sende {command} an {self.current_port} ...", False)
        threading.Thread(target=self._send_worker, args=(self.current_port, command), daemon=True).start()

    def _send_worker(self, port: str, command: str) -> None:
        try:
            with serial.Serial(port, baudrate=115_200, timeout=2, write_timeout=2) as connection:
                time.sleep(0.2)
                connection.reset_input_buffer()
                connection.write((command + "\n").encode("ascii"))
                connection.flush()
                response = connection.readline().decode("utf-8", errors="replace").strip()
            self.messages.put((False, "Pico: " + (response or f"{command} gesendet.")))
        except serial.SerialException as error:
            self.messages.put((True, f"{port} konnte nicht geoeffnet werden: {error}"))

    def button(self, rect: pygame.Rect, label: str, mouse: tuple[int, int]) -> bool:
        hovered = rect.collidepoint(mouse)
        pygame.draw.rect(self.screen, PANEL_HOVER if hovered else PANEL, rect, border_radius=7)
        pygame.draw.rect(self.screen, CYAN if hovered else (53, 83, 112), rect, width=1, border_radius=7)
        surface = self.font.render(label, True, TEXT)
        self.screen.blit(surface, surface.get_rect(center=rect.center))
        return hovered

    def text(self, value: str, x: int, y: int, color: tuple[int, int, int] = TEXT, *, small: bool = False) -> None:
        surface = (self.small_font if small else self.font).render(value, True, color)
        self.screen.blit(surface, (x, y))

    def draw(self, mouse: tuple[int, int]) -> dict[str, pygame.Rect]:
        self.screen.fill(BACKGROUND)
        pygame.draw.rect(self.screen, PANEL, (18, 18, WIDTH - 36, HEIGHT - 36), border_radius=11)
        title = self.title_font.render("WS2815 LED-STREIFEN", True, CYAN)
        self.screen.blit(title, (42, 40))
        self.text("BTF-LIGHTING 12 V | 150 LEDs | GP0 -> DI | GP1 -> BI", 44, 79, MUTED, small=True)
        pygame.draw.line(self.screen, (53, 83, 112), (42, 106), (678, 106), 1)

        self.text("PICO-PORT", 44, 126, MUTED, small=True)
        port_box = pygame.Rect(44, 149, 276, 42)
        pygame.draw.rect(self.screen, (16, 27, 42), port_box, border_radius=6)
        pygame.draw.rect(self.screen, (53, 83, 112), port_box, 1, border_radius=6)
        self.text(self.current_port, 61, 160)
        previous = pygame.Rect(238, 154, 34, 32)
        following = pygame.Rect(278, 154, 34, 32)
        refresh = pygame.Rect(334, 149, 183, 42)
        self.button(previous, "<", mouse)
        self.button(following, ">", mouse)
        self.button(refresh, "PORTS AKTUALISIEREN", mouse)

        self.text("IMPULSDAUER", 44, 221, MUTED, small=True)
        slider = pygame.Rect(44, 251, 474, 8)
        pygame.draw.rect(self.screen, (45, 65, 87), slider, border_radius=4)
        progress = (self.duration_ms - 200) / 4800
        pygame.draw.rect(self.screen, CYAN, (slider.x, slider.y, int(slider.width * progress), slider.height), border_radius=4)
        thumb_x = slider.x + int(slider.width * progress)
        pygame.draw.circle(self.screen, (235, 250, 255), (thumb_x, slider.centery), 9)
        self.text(f"{self.duration_ms} ms", 540, 244, CYAN)

        impulse = pygame.Rect(44, 295, 304, 52)
        off = pygame.Rect(364, 295, 304, 52)
        self.button(impulse, "LICHTIMPULS SENDEN", mouse)
        self.button(off, "STREIFEN AUSSCHALTEN", mouse)

        self.text("STATUS", 44, 370, MUTED, small=True)
        self.text(self.status, 44, 390, self.status_color, small=True)
        return {"previous": previous, "following": following, "refresh": refresh, "slider": slider, "impulse": impulse, "off": off}

    def update_slider(self, slider: pygame.Rect, position_x: int) -> None:
        fraction = min(1.0, max(0.0, (position_x - slider.x) / slider.width))
        self.duration_ms = int(round((200 + fraction * 4800) / 50) * 50)

    def run(self) -> None:
        controls: dict[str, pygame.Rect] = {}
        dragging_slider = False
        while self.running:
            mouse = pygame.mouse.get_pos()
            for event in pygame.event.get():
                if event.type == pygame.QUIT:
                    self.running = False
                elif event.type == pygame.MOUSEBUTTONDOWN and event.button == 1:
                    if controls.get("slider", pygame.Rect(0, 0, 0, 0)).collidepoint(event.pos):
                        dragging_slider = True
                        self.update_slider(controls["slider"], event.pos[0])
                    elif controls.get("previous", pygame.Rect(0, 0, 0, 0)).collidepoint(event.pos):
                        self.port_index = (self.port_index - 1) % len(self.ports)
                    elif controls.get("following", pygame.Rect(0, 0, 0, 0)).collidepoint(event.pos):
                        self.port_index = (self.port_index + 1) % len(self.ports)
                    elif controls.get("refresh", pygame.Rect(0, 0, 0, 0)).collidepoint(event.pos):
                        self.refresh_ports()
                    elif controls.get("impulse", pygame.Rect(0, 0, 0, 0)).collidepoint(event.pos):
                        self.send_command(f"PULSE {self.duration_ms}")
                    elif controls.get("off", pygame.Rect(0, 0, 0, 0)).collidepoint(event.pos):
                        self.send_command("OFF")
                elif event.type == pygame.MOUSEBUTTONUP and event.button == 1:
                    dragging_slider = False
                elif event.type == pygame.MOUSEMOTION and dragging_slider:
                    self.update_slider(controls["slider"], event.pos[0])

            try:
                while True:
                    failed, message = self.messages.get_nowait()
                    self.set_status(message, failed)
            except queue.Empty:
                pass

            controls = self.draw(mouse)
            pygame.display.flip()
            self.clock.tick(60)
        pygame.quit()


if __name__ == "__main__":
    LedImpulseApp().run()
