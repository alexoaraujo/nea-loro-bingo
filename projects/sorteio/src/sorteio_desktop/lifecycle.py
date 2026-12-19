"""Modelo isolado de ciclo de vida da tela; NÃO implementa regras do Sorteio.exe.

As transições abaixo são uma política explícita da nova aplicação para testes de
interface. Não devem ser interpretadas como semântica recuperada do executável.
Não gera bolas, não usa relógios/timers, não acessa COM, ADO ou SQL.
"""
from __future__ import annotations

from dataclasses import dataclass
from enum import Enum


class RoundState(str, Enum):
    DRAFT = "draft"
    READY = "ready"
    RUNNING = "running"
    PAUSED = "paused"
    CANCELLED = "cancelled"
    FINISHED = "finished"


class InvalidTransition(ValueError):
    """Operação incompatível com o estado atual."""


@dataclass(frozen=True)
class LifecycleEvent:
    previous: RoundState
    current: RoundState
    action: str


class RoundLifecycle:
    """Máquina de estados determinística para orquestração da interface."""

    _TRANSITIONS = {
        (RoundState.DRAFT, "prepare"): RoundState.READY,
        (RoundState.READY, "start"): RoundState.RUNNING,
        (RoundState.RUNNING, "pause"): RoundState.PAUSED,
        (RoundState.PAUSED, "resume"): RoundState.RUNNING,
        (RoundState.READY, "cancel"): RoundState.CANCELLED,
        (RoundState.RUNNING, "cancel"): RoundState.CANCELLED,
        (RoundState.PAUSED, "cancel"): RoundState.CANCELLED,
        (RoundState.RUNNING, "finish"): RoundState.FINISHED,
        (RoundState.PAUSED, "finish"): RoundState.FINISHED,
    }

    def __init__(self) -> None:
        self._state = RoundState.DRAFT
        self._events: list[LifecycleEvent] = []

    @property
    def state(self) -> RoundState:
        return self._state

    @property
    def events(self) -> tuple[LifecycleEvent, ...]:
        return tuple(self._events)

    def apply(self, action: str) -> LifecycleEvent:
        key = (self._state, action)
        target = self._TRANSITIONS.get(key)
        if target is None:
            raise InvalidTransition(
                f"Ação {action!r} não permitida no estado {self._state.value!r}"
            )
        event = LifecycleEvent(self._state, target, action)
        self._state = target
        self._events.append(event)
        return event
