import pytest

from sorteio_desktop.lifecycle import (
    InvalidTransition,
    RoundLifecycle,
    RoundState,
)


def test_happy_path_prepare_start_pause_resume_finish():
    machine = RoundLifecycle()
    assert machine.state is RoundState.DRAFT
    machine.apply("prepare")
    machine.apply("start")
    machine.apply("pause")
    machine.apply("resume")
    event = machine.apply("finish")
    assert event.previous is RoundState.RUNNING
    assert machine.state is RoundState.FINISHED
    assert [item.action for item in machine.events] == [
        "prepare", "start", "pause", "resume", "finish"
    ]


@pytest.mark.parametrize("action", ["start", "pause", "resume", "cancel", "finish"])
def test_actions_not_allowed_from_draft(action):
    machine = RoundLifecycle()
    with pytest.raises(InvalidTransition):
        machine.apply(action)
    assert machine.state is RoundState.DRAFT
    assert machine.events == ()


def test_cancelled_round_is_terminal():
    machine = RoundLifecycle()
    machine.apply("prepare")
    machine.apply("cancel")
    assert machine.state is RoundState.CANCELLED
    with pytest.raises(InvalidTransition):
        machine.apply("start")


def test_event_history_is_immutable_to_callers():
    machine = RoundLifecycle()
    machine.apply("prepare")
    history = machine.events
    assert isinstance(history, tuple)
    assert len(history) == 1
