import numpy as np
import pytest

from app.services import avr_geometry


def test_native_caliper_returns_actual_asymmetric_edges_and_keeps_diameter_api():
    green = np.full((100, 100), .7, np.float32)
    green[:, 42:58] = .25
    center_x = 47.
    caliper = avr_geometry.native_edge_caliper(green, 50., center_x, np.array([0., 1.]), 8.)
    assert caliper is not None
    assert caliper['p1_xy'][1] == caliper['p2_xy'][1] == 50.
    assert caliper['p1_xy'][0] == pytest.approx(41.5, abs=.5)
    assert caliper['p2_xy'][0] == pytest.approx(57.5, abs=.5)
    assert abs((caliper['p1_xy'][0] + caliper['p2_xy'][0]) / 2 - center_x) > 1.
    assert np.linalg.norm(np.array(caliper['p2_xy']) - caliper['p1_xy']) == pytest.approx(caliper['diameter_px'])
    assert avr_geometry.native_edge_diameter(green, 50., center_x, np.array([0., 1.]), 8.) == caliper['diameter_px']


@pytest.mark.parametrize('p1,p2,expected', [
    ([190., 130.], [220., 130.], True),
    ([188., 130.], [208., 130.], False),
    ([210., 130.], [224., 130.], False),
    ([189.9, 121.], [189.9, 139.], False),  # Both ends inside, chord enters the inner hole.
    ([200., 130.], [200., 130.], False),
])
def test_zone_guard_checks_true_edges_and_the_entire_segment(p1, p2, expected):
    disc = dict(center_x=130., center_y=130., radius_px=30.)
    assert avr_geometry._caliper_in_zone(dict(p1_xy=p1, p2_xy=p2), disc) is expected


def test_tracing_rejects_center_inside_but_outer_edge_outside_zone():
    mask = np.zeros((260, 260), bool)
    mask[75:185, 204:224] = True
    image = np.full((260, 260, 3), 180, np.uint8)
    image[mask] = 60
    result = avr_geometry.trace_root_calibers(image, mask, np.ones(mask.shape),
                                            dict(center_x=130., center_y=130., radius_px=30.))
    assert result['arteries'] == []
    assert sum(r.get('excluded_zone_samples', 0) for r in result['rejected']) > 0


def test_ordered_centerline_follows_folded_path_without_raster_jumps():
    path = [(y, 10) for y in range(10, 41)]
    path += [(40, x) for x in range(11, 31)]
    path += [(y, 30) for y in range(39, 9, -1)]
    scrambled = np.array(sorted(path), np.float32)
    points, arc = avr_geometry._ordered_centerline(scrambled)
    np.testing.assert_array_equal(points, path)
    np.testing.assert_allclose(np.diff(arc), 1.)
    assert arc[-1] == 80.


def test_ordered_centerline_keeps_diagonal_stairs_without_corner_shortcuts():
    original = np.array([[0, 0], [0, 1], [1, 1], [2, 2]], np.float32)
    points, arc = avr_geometry._ordered_centerline(original[::-1])
    np.testing.assert_array_equal(points, original)
    np.testing.assert_allclose(np.diff(arc), [1., 1., np.sqrt(2)])


def test_folded_centerline_tangent_does_not_mix_the_nearby_return_arm(monkeypatch):
    mask = np.zeros((200, 200), bool)
    mask[96, 145:166] = True
    mask[97:102, 165] = True
    mask[101, 145:166] = True
    normals = []
    def observe(green, y, x, normal, radius):
        if y == 96 and 147 <= x <= 150:
            normals.append(normal.copy())
        return None
    monkeypatch.setattr(avr_geometry, 'native_edge_caliper', observe)
    avr_geometry.trace_root_calibers(np.full((200, 200, 3), 180, np.uint8), mask,
        np.ones(mask.shape), dict(center_x=100., center_y=100., radius_px=23.))
    assert normals
    assert all(abs(normal[0]) > .999 for normal in normals)


@pytest.mark.parametrize('points', [
    [(0, 0), (0, 1), (1, 1), (1, 0)],
    [(0, 1), (1, 1), (2, 1), (1, 0), (1, 2)],
    [(0, 0), (0, 1), (5, 5), (5, 6)],
])
def test_ordered_centerline_abstains_on_loops_forks_and_disconnected_fragments(points):
    assert avr_geometry._ordered_centerline(np.array(points, np.float32)) is None


def _radial_strip(end):
    mask = np.zeros((260, 260), bool)
    mask[128:133, 185:end] = True
    image = np.full((260, 260, 3), 180, np.uint8)
    image[mask] = 60
    return image, mask


def test_dense_short_root_does_not_count_adjacent_cuts_as_independent_samples():
    image, mask = _radial_strip(202)
    traced = avr_geometry.trace_root_calibers(image, mask, np.ones(mask.shape),
                                            dict(center_x=130., center_y=130., radius_px=30.))
    assert not traced['arteries']
    assert any(r.get('excluded_spacing_samples', 0) > 0 for r in traced['rejected'])


def test_accepted_calipers_are_arc_spaced_and_have_valid_endpoints():
    image, mask = _radial_strip(219)
    disc = dict(center_x=130., center_y=130., radius_px=30.)
    traced = avr_geometry.trace_root_calibers(image, mask, np.ones(mask.shape), disc)
    assert len(traced['arteries']) == 1
    vessel = traced['arteries'][0]
    assert vessel['samples'] >= 3
    for section in vessel['cross_sections']:
        assert avr_geometry._caliper_in_zone(section, disc)
        assert np.linalg.norm(np.array(section['p2_xy']) - section['p1_xy']) == pytest.approx(section['diameter_px'])
    for left, right in zip(vessel['cross_sections'], vessel['cross_sections'][1:]):
        assert right['arc_position_px'] - left['arc_position_px'] >= 1.5 * max(left['diameter_px'], right['diameter_px']) - 1e-6


def test_spacing_uses_the_larger_previous_caliber_when_the_vessel_narrows(monkeypatch):
    image, mask = _radial_strip(219)
    widths = []
    def measure(green, y, x, normal, radius):
        width = 6. if not widths else 4.
        widths.append(width)
        center = np.array([x, y])
        return dict(diameter_px=width, p1_xy=(center-width/2*normal[::-1]).tolist(),
                    p2_xy=(center+width/2*normal[::-1]).tolist())
    monkeypatch.setattr(avr_geometry, 'native_edge_caliper', measure)
    traced = avr_geometry.trace_root_calibers(image, mask, np.ones(mask.shape),
        dict(center_x=130., center_y=130., radius_px=30.))
    sections = traced['arteries'][0]['cross_sections']
    assert sections[0]['diameter_px'] == 6. and sections[1]['diameter_px'] == 4.
    assert sections[1]['arc_position_px'] - sections[0]['arc_position_px'] >= 9. - 1e-6


def test_v9_protocol_identifies_endpoint_and_spacing_rules_without_fabricating_avr():
    from app.services.avr_service import measure_avr_prediction
    rgb = np.full((260, 260, 3), 180, np.uint8)
    model = dict(model_type='RRWNET_RITE', dataset_id='AVRDB', sha256='a' * 64)
    result = measure_avr_prediction(rgb, model, dict(center_x=130., center_y=130., radius_px=30.),
                                    np.zeros((260, 260), np.uint8), np.zeros((260, 260)))
    assert '-native-edge-v9-' in result['model_version']
    protocol = result['measurement_protocol']
    assert protocol['version'] == 'zone-b-six-native-edge-graph-v9'
    assert protocol['caliper_endpoint_policy'] == 'ENTIRE_SEGMENT_WITHIN_ZONE_B'
    assert protocol['sampling'] == 'ORDERED_SKELETON_ARC'
    assert protocol['minimum_caliper_spacing_factor'] == 1.5
    assert result['avr'] is result['crae_px'] is result['crve_px'] is None
    assert not result['measurement_available'] and not result['risk_available']
