import numpy as np
from app.services.tortuosity import compute_vessel_tortuosity_and_branches


def test_research_does_not_replace_missing_segments_with_one():
    for mask in [np.zeros((32,32),dtype=bool), np.eye(4,dtype=bool)]:
        assert compute_vessel_tortuosity_and_branches(mask,require_valid_segments=True)[0] is None
        assert compute_vessel_tortuosity_and_branches(mask)[0] == 1.0


def test_research_straight_segment_is_measured_as_one():
    mask=np.zeros((64,64),dtype=bool)
    mask[32,8:56]=True
    assert compute_vessel_tortuosity_and_branches(mask,require_valid_segments=True)==(1.0,0)
