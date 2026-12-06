export const positiveDecisionSupport = {
  version: 'aura-cds-dr-v1', scope: 'DR_SCREENING_RESEARCH',
  screeningStatus: 'POSITIVE', reviewPriority: 'PRIORITY_REVIEW',
  summary: 'Mô hình ghi nhận dấu hiệu DR trong ảnh sàng lọc.',
  probabilityDr: 0.61, decisionThreshold: 0.5,
  drModelVersion: 'resnet34-aptos-25e2fb41f73539e9',
  drCheckpointSha256: '25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494',
  clinicalRiskAvailable: false, clinicalRiskLevel: null,
  findings: [{ code: 'DR_SCREENING', message: 'Dấu hiệu DR từ mô hình nghiên cứu.' }],
  warnings: [{ code: 'UNCALIBRATED', message: 'Điểm mô hình chưa được hiệu chỉnh xác suất.' }],
  recommendations: [{ code: 'COMPARE', message: 'Bác sĩ đối chiếu ảnh gốc và Grad-CAM trước khi kết luận.' }],
  unsupportedConditions: ['HYPERTENSION', 'STROKE', 'CARDIOVASCULAR_RISK', 'ICDR_GRADING', 'OCT'],
} as const

export const clinicalReview = {
  drFinding: 'UNDETERMINED', conclusion: 'Cần đánh giá thêm.',
  recommendation: 'Đối chiếu khám và ảnh trước khi kết luận.',
  aiResultVersion: 2, cdsVersion: 'aura-cds-dr-v1',
} as const

export const screeningResearch = {
  avr: { measurement_available: false, avr: null, crae_px: null, crve_px: null,
    unavailable_reason: 'INCOMPLETE_ZONE_B', model_version: 'avr-v8', model_sha256: 'a'.repeat(64) },
  dr: { probability_dr: 0.61, model_version: 'resnet34-aptos-25e2fb41f73539e9',
    checkpoint_sha256: '25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494',
    gradcam_method: 'GRAD_CAM', gradcam_geometry: 'FUNDUS_FOV_PAD_384_V1' },
} as const
