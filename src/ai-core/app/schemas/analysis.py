"""
Analysis request and response schemas for AURA AI Service (Module M4).
Conforms strictly to OpenAPI 1.2.0 contract and JSON schemas for Sprint 3
(SCRUM-329, SCRUM-330, SCRUM-331) while preserving explicit mock test support.
"""
from typing import Any, Dict, List, Optional, Literal
from pydantic import BaseModel, ConfigDict, Field, model_validator

from .common import AnalysisMode, AnalysisStatus, EyeSide, RiskLevel


class AnalysisRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")

    request_id: str = Field(..., description="Mã định danh duy nhất của yêu cầu (UUID analysisId)")
    patient_id: Optional[str] = Field(
        None,
        description="Mã định danh bệnh nhân (bắt buộc null trên đường truyền Worker -> AI theo contract 1.2.0)",
    )
    eye_side: EyeSide = Field(EyeSide.UNKNOWN, description="Mắt trái / mắt phải / không xác định")
    mode: AnalysisMode = Field(AnalysisMode.RETINA_VESSELS, description="Chế độ phân tích")
    modality: str = Field("FUNDUS", description="Loại ảnh y tế: FUNDUS (OCT bị từ chối HTTP 422)")
    image_base64: str = Field(..., description="Chuỗi ảnh Base64 trần (PNG/JPEG)")
    include_mask: bool = Field(True, description="Trả về ảnh mặt nạ nhị phân")
    include_overlay: bool = Field(True, description="Trả về ảnh phủ viền mạch")


class ImageInfo(BaseModel):
    model_config = ConfigDict(extra="forbid")

    width: int = Field(..., ge=1)
    height: int = Field(..., ge=1)
    channels: int = Field(3)
    eye_side: EyeSide = EyeSide.UNKNOWN
    modality: str = "FUNDUS"


class VesselMetrics(BaseModel):
    model_config = ConfigDict(extra="forbid")

    vessel_density: float = Field(
        ...,
        ge=0.0,
        le=1.0,
        description="Tỷ lệ pixel mạch máu foreground trên tổng diện tích ảnh gốc",
    )
    tortuosity_index: Optional[float] = Field(
        None,
        description="Chỉ số xoắn mạch máu (null với Frangi baseline v0.2)",
    )
    av_ratio: Optional[float] = Field(
        None,
        description="Tỷ lệ đường kính động mạch / tĩnh mạch (null với Frangi baseline v0.2)",
    )
    fractal_dimension: Optional[float] = Field(
        None,
        description="Số chiều Fractal phân nhánh (null với Frangi baseline v0.2)",
    )
    branching_points: Optional[int] = Field(
        None,
        ge=0,
        description="Số điểm phân nhánh mạch máu (null với Frangi baseline v0.2)",
    )


class RiskAssessment(BaseModel):
    model_config = ConfigDict(extra="forbid")

    risk_score: float = Field(..., ge=0.0, le=1.0, description="Điểm rủi ro chuẩn hóa (0.0 -> 1.0)")
    risk_level: RiskLevel = Field(..., description="Mức độ rủi ro: LOW, MODERATE, HIGH")
    confidence_score: float = Field(..., ge=0.0, le=1.0, description="Độ tin cậy (0.0 -> 1.0)")
    indicators: List[str] = Field(..., description="Danh sách các nhận định")
    disclaimer: str = Field(
        "Kết quả ước lượng dựa trên phân tích hình thái học võng mạc (Heuristic). "
        "Mang tính chất tham khảo kỹ thuật, không thay thế chẩn đoán y khoa chính thức từ bác sĩ chuyên khoa.",
        min_length=1,
        description="Tuyên bố miễn trừ trách nhiệm y khoa bắt buộc",
    )


class SegmentationResult(BaseModel):
    model_config = ConfigDict(extra="forbid")

    mask_format: str = "png_base64"
    mask_base64: Optional[str] = None
    overlay_base64: Optional[str] = None
    av_overlay_base64: Optional[str] = Field(None, exclude_if=lambda value: value is None)
    gradcam_base64: Optional[str] = Field(None, exclude_if=lambda value: value is None)


class AvrResearchResult(BaseModel):
    model_config = ConfigDict(extra="forbid")
    measurement_available: bool
    avr: Optional[float] = Field(None, gt=0, allow_inf_nan=False)
    crae_px: Optional[float] = Field(None, gt=0, allow_inf_nan=False)
    crve_px: Optional[float] = Field(None, gt=0, allow_inf_nan=False)
    unavailable_reason: Optional[str] = None
    model_version: str = Field(min_length=1)
    model_sha256: str = Field(pattern=r"^[a-f0-9]{64}$")

    @model_validator(mode="after")
    def validate_measurement(self):
        values = (self.avr, self.crae_px, self.crve_px)
        if self.measurement_available:
            if any(value is None for value in values) or self.unavailable_reason is not None:
                raise ValueError("Available AVR requires finite measurements and no unavailable reason.")
            if abs(self.avr - self.crae_px / self.crve_px) > 1e-6:
                raise ValueError("AVR must equal CRAE / CRVE.")
        elif any(value is not None for value in values) or not self.unavailable_reason:
            raise ValueError("Unavailable AVR requires null measurements and a reason.")
        return self


class DrResearchResult(BaseModel):
    model_config = ConfigDict(extra="forbid")
    probability_dr: float = Field(
        ge=0,
        le=1,
        allow_inf_nan=False,
        description="Binary DR research score (HRF or APTOS); uncalibrated, never an ICDR clinical grade.",
    )
    model_version: str = Field(min_length=1)
    checkpoint_sha256: str = Field(pattern=r"^[a-f0-9]{64}$")
    gradcam_method: Literal["GRAD_CAM"] = Field(
        description="Autograd gradient attribution on ResNet34 layer4.",
    )
    gradcam_geometry: Literal["IMAGENET_CENTER_CROP_224", "FUNDUS_FOV_PAD_384_V1"] = Field(
        description=(
            "Transform coordinates: Resize(shorter_edge=256) -> CenterCrop(224x224) "
            "-> ImageNet normalization for HRF; APTOS uses full-FOV square padding -> 384x384 "
            "-> ImageNet normalization. Neither is native full-image lesion segmentation."
        ),
    )


class SystemicFinding(BaseModel):
    model_config = ConfigDict(extra="forbid")
    label: Literal['odir_h_label', 'hypertension', 'coronary_artery_disease', 'stroke_history']
    target: str = Field(min_length=1)
    dataset: Literal['ODIR', 'RET_AMRITA']
    status: Literal['REVIEW_SIGNAL', 'NO_MODEL_SIGNAL', 'INSUFFICIENT_EVIDENCE']
    score: Optional[float] = Field(None, ge=0, le=1, allow_inf_nan=False)
    threshold: Optional[float] = Field(None, gt=0, lt=1, allow_inf_nan=False)
    summary: str = Field(min_length=1)
    score_interpretation: Literal['WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE',
                                  'UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY']

    @model_validator(mode='after')
    def validate_finding(self):
        expected_dataset = 'ODIR' if self.label == 'odir_h_label' else 'RET_AMRITA'
        if self.dataset != expected_dataset:
            raise ValueError('Source label and dataset differ.')
        if self.status == 'INSUFFICIENT_EVIDENCE':
            if (self.label not in ('coronary_artery_disease', 'stroke_history')
                    or self.score is not None or self.threshold is not None
                    or self.score_interpretation != 'WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE'):
                raise ValueError('Insufficient evidence must withhold score and threshold.')
        elif (self.label in ('coronary_artery_disease', 'stroke_history')
              or self.score is None or self.threshold is None
              or (self.status == 'REVIEW_SIGNAL') != (self.score >= self.threshold)
              or self.score_interpretation != 'UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY'):
            raise ValueError('Finding does not match selected V1 evidence or its threshold.')
        if self.status != 'INSUFFICIENT_EVIDENCE':
            expected = .5035555166917055 if self.label == 'odir_h_label' else .3812116183078565
            if abs(self.threshold - expected) > 1e-12:
                raise ValueError('The selected V1 threshold differs.')
        return self


class SystemicResearchResult(BaseModel):
    model_config = ConfigDict(extra='forbid')
    status: Literal['AVAILABLE', 'UNAVAILABLE']
    model_version: Optional[str] = None
    model_sha256: Optional[str] = None
    findings: List[SystemicFinding]
    views_received: Literal[1]
    clinical_risk_available: Literal[False] = False
    clinical_risk_level: None = None
    physician_review_required: Literal[True] = True
    unavailable_reason: Optional[str] = None
    limitations: List[str]

    @model_validator(mode='after')
    def validate_provenance(self):
        if self.status == 'AVAILABLE':
            if (self.model_version != 'aura-systemic-findings-linear-v1'
                    or self.model_sha256 != '867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d'
                    or self.unavailable_reason is not None
                    or len(self.findings) != 4
                    or {v.label for v in self.findings} != {'odir_h_label', 'hypertension', 'coronary_artery_disease', 'stroke_history'}):
                raise ValueError('Systemic findings require the selected complete V1 provenance.')
        elif self.model_version is not None or self.model_sha256 is not None or self.findings or not self.unavailable_reason:
            raise ValueError('Unavailable systemic inference cannot claim verified findings.')
        return self


class CadV2Evidence(BaseModel):
    model_config = ConfigDict(extra="forbid")
    status: Literal['AVAILABLE', 'UNAVAILABLE']
    score: Optional[float] = Field(None, ge=0, le=1)
    model_sha256: Optional[str] = None
    geometry: Literal['RET_FULL_FRAME_PAD384_V2']

    @model_validator(mode='after')
    def verified_evidence(self):
        from ..services.cad_review_v2 import MODEL_SHA256
        if self.status == 'AVAILABLE':
            if self.score is None or self.model_sha256 != MODEL_SHA256:
                raise ValueError('Invalid CAD V2 provenance')
        elif self.score is not None or self.model_sha256 is not None:
            raise ValueError('Unavailable CAD V2 cannot expose a score')
        return self


class ResearchResults(BaseModel):
    model_config = ConfigDict(extra="forbid")
    avr: AvrResearchResult
    dr: DrResearchResult
    cad_v2: Optional[CadV2Evidence] = Field(None, exclude_if=lambda value: value is None)
    systemic: Optional[SystemicResearchResult] = Field(None, exclude_if=lambda value: value is None)


class AnalysisWarning(BaseModel):
    model_config = ConfigDict(extra="forbid")

    code: str = Field(
        ...,
        min_length=1,
        description="Mã cảnh báo máy đọc được.",
    )
    message: str = Field(
        ...,
        min_length=1,
        description="Nội dung cảnh báo.",
    )


class AnalysisResponse(BaseModel):
    model_config = ConfigDict(extra="forbid")

    request_id: str
    patient_id: Optional[str] = None
    timestamp: str

    status: AnalysisStatus = AnalysisStatus.WARNING

    warnings: List[AnalysisWarning] = Field(
        default_factory=list,
        description=(
            "Cảnh báo đi kèm kết quả phân tích. "
            "WARNING không mặc định đồng nghĩa ảnh kém chất lượng."
        ),
    )

    is_mock: bool = Field(
        False,
        description="True nếu tạo bởi Mock Engine; False khi chạy thuật toán Frangi thật.",
    )

    model_version: str = Field(
        "frangi-v0.2",
        min_length=1,
        description="Phiên bản thuật toán hoặc mô hình.",
    )

    config_version: str = Field(
        "s3-frangi-1.0.0",
        min_length=1,
        description="Phiên bản cấu hình xử lý.",
    )

    threshold_version: str = Field(
        "frangi-threshold-0.02-v1",
        min_length=1,
        description="Phiên bản cấu hình ngưỡng.",
    )

    limitations: str = Field(
        "Segmentation research baseline; no clinical risk assessment.",
        min_length=1,
        description="Giới hạn kỹ thuật của phiên bản hiện tại.",
    )

    processing_time_ms: float = Field(..., ge=0.0)
    image_info: ImageInfo
    metrics: VesselMetrics
    risk_available: Optional[bool] = Field(
        None,
        description="False khi thuật toán chỉ phân vùng mạch máu và không cung cấp đánh giá rủi ro.",
    )
    risk_assessment: Optional[RiskAssessment] = None
    segmentation: Optional[SegmentationResult] = None
    research: Optional[ResearchResults] = Field(None, exclude_if=lambda value: value is None)

    @model_validator(mode="after")
    def _validate_risk_invariants(self) -> "AnalysisResponse":
        if self.risk_available is None:
            self.risk_available = self.risk_assessment is not None
        if not self.risk_available and self.risk_assessment is not None:
            raise ValueError("risk_assessment must be null when risk_available is false.")
        if self.risk_available and self.risk_assessment is None:
            raise ValueError("risk_assessment is required when risk_available is true.")
        if self.research is not None and self.is_mock:
            raise ValueError("research results cannot be flagged as mock.")
        if self.research is not None and self.risk_available:
            raise ValueError("research results cannot provide clinical risk assessment.")
        if self.research is not None and self.metrics.av_ratio != self.research.avr.avr:
            raise ValueError("metrics.av_ratio must match the research AVR measurement.")
        return self


class ErrorResponse(BaseModel):
    model_config = ConfigDict(extra="forbid")

    error_code: str = Field(..., min_length=1, description="Mã lỗi máy đọc được")
    message: str = Field(..., min_length=1, description="Thông điệp mô tả lỗi chi tiết")
    details: Optional[Dict[str, Any]] = Field(None, description="Chi tiết lỗi bổ sung (nếu có)")
    timestamp: str = Field(..., description="Thời điểm xảy ra lỗi theo chuẩn ISO 8601 UTC kết thúc bằng Z")
