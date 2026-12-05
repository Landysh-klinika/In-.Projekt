"""Rule checks on synthetic, idealized hand poses (image coordinates, y grows downwards)."""

from gesture_service import rules

FINGER_X = {"index": 0.44, "middle": 0.5, "ring": 0.56, "pinky": 0.62}


def make_hand(fingers_extended: bool, thumb: str) -> list[tuple[float, float, float]]:
    """thumb: "spread" (open palm), "up", "tucked"."""
    lm = [(0.0, 0.0, 0.0)] * 21
    lm[0] = (0.5, 0.8, 0.0)  # wrist
    for name, (mcp, pip, dip, tip) in {
        "index": (5, 6, 7, 8),
        "middle": (9, 10, 11, 12),
        "ring": (13, 14, 15, 16),
        "pinky": (17, 18, 19, 20),
    }.items():
        x = FINGER_X[name]
        lm[mcp] = (x, 0.6, 0.0)
        if fingers_extended:
            lm[pip], lm[dip], lm[tip] = (x, 0.5, 0.0), (x, 0.45, 0.0), (x, 0.4, 0.0)
        else:  # curled: tip comes back towards the wrist
            lm[pip], lm[dip], lm[tip] = (x, 0.53, 0.0), (x, 0.6, 0.0), (x, 0.66, 0.0)
    thumb = {
        "spread": [(0.44, 0.75), (0.38, 0.7), (0.32, 0.64), (0.28, 0.58)],
        "up": [(0.44, 0.7), (0.45, 0.58), (0.45, 0.5), (0.45, 0.42)],
        "tucked": [(0.45, 0.72), (0.46, 0.66), (0.47, 0.62), (0.48, 0.6)],
    }[thumb]
    for i, (x, y) in enumerate(thumb, start=1):
        lm[i] = (x, y, 0.0)
    return lm


def flip_vertical(lm):
    return [(x, 1.6 - y, z) for x, y, z in lm]


PALM = make_hand(True, "spread")
LIKE = make_hand(False, "up")
DISLIKE = flip_vertical(LIKE)
FIST = make_hand(False, "tucked")


def test_open_palm():
    assert rules.open_palm(PALM) > 0.9
    assert rules.thumbs_up(PALM) == 0
    assert rules.classify(PALM)[0] == "open_palm"


def test_thumbs_up():
    assert rules.thumbs_up(LIKE) > 0.9
    assert rules.thumbs_down(LIKE) == 0
    assert rules.open_palm(LIKE) == 0
    assert rules.classify(LIKE)[0] == "thumbs_up"


def test_thumbs_down():
    assert rules.thumbs_down(DISLIKE) > 0.9
    assert rules.thumbs_up(DISLIKE) == 0
    assert rules.classify(DISLIKE)[0] == "thumbs_down"


def test_fist_is_nothing():
    for rule in rules.RULES.values():
        assert rule(FIST) < 0.1


def test_rules_are_scale_invariant():
    small = [(0.5 + (x - 0.5) * 0.4, 0.5 + (y - 0.5) * 0.4, z) for x, y, z in LIKE]
    assert abs(rules.thumbs_up(small) - rules.thumbs_up(LIKE)) < 1e-9


def test_finger_ratio_extremes():
    assert rules.finger_extension_ratio(PALM, "index") > 1.25
    assert rules.finger_extension_ratio(FIST, "index") < 0.9


def test_open_palm_with_thumb_next_to_fingers():
    palm_thumb_tucked = make_hand(True, "tucked")
    assert rules.open_palm(palm_thumb_tucked) > 0.9
    assert rules.classify(palm_thumb_tucked)[0] == "open_palm"
