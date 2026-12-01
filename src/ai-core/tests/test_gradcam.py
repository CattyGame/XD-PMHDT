"""Requires the optional CNN environment; gradients must depend on actual model weights."""
import numpy as np
import pytest

torch = pytest.importorskip('torch')
torchvision = pytest.importorskip('torchvision')

from app.services.dr_aptos_service import gradient_cam


def test_gradcam_uses_gradient_and_removes_hook():
    torch.set_num_threads(2)
    torch.manual_seed(1)
    model = torchvision.models.resnet34(weights=None).eval()
    model.fc = torch.nn.Linear(model.fc.in_features, 1)
    with torch.no_grad():
        model.fc.weight.fill_(1)
    tensor = torch.rand(1, 3, 64, 64)
    probability, heatmap = gradient_cam(model, tensor)
    assert 0 <= probability <= 1 and heatmap.shape == (2, 2)
    assert np.isfinite(heatmap).all() and heatmap.max() > 0
    assert len(model.layer4._forward_hooks) == 0
    with torch.no_grad():
        model.fc.weight.zero_()
    _, zero_gradient_heatmap = gradient_cam(model, tensor)
    assert np.count_nonzero(zero_gradient_heatmap) == 0
    assert len(model.layer4._forward_hooks) == 0
