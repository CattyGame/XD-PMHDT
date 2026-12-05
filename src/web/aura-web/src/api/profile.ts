import type { BackendContext } from './backendContext'
import { AnalysisResultError, authorizedApiResponse } from './analysisResult'
import { validBatchId } from './batchProgress'

export type MedicalDetails = Readonly<{
  dateOfBirth: string | null
  gender: 'MALE' | 'FEMALE' | 'OTHER' | 'UNKNOWN' | null
  medicalHistory: { hasDiabetes: boolean | null; hasHypertension: boolean | null; notes: string | null; otherConditions: string | null } | null
}>

export type UserProfile = Readonly<{
  accountId: string
  displayName: string
  phone: string | null
  patientId: string | null
  personalTenantId: string | null
  profileVersion: number
  email: string | null
  medicalDetails?: MedicalDetails | null
}>

export type UpdateMyProfileInput = Readonly<{
  displayName: string
  phone: string | null
  expectedVersion: number
  medicalDetails?: MedicalDetails
}>

const PHONE_REGEX = /^[0-9+\-\s().]{6,32}$/

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function invalidResponse(): never {
  throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE')
}

export function validateMedicalDetails(value: unknown): string | null {
  if (!isRecord(value)) return 'Thông tin y tế không hợp lệ.'
  const dob = value.dateOfBirth
  if (dob !== null && (typeof dob !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(dob) ||
    dob < '1900-01-01' || dob > new Date().toISOString().slice(0, 10) ||
    !Number.isFinite(Date.parse(dob)) || new Date(dob).toISOString().slice(0, 10) !== dob))
    return 'Ngày sinh phải hợp lệ, từ năm 1900 đến hôm nay.'
  if (value.gender !== null && (typeof value.gender !== 'string' || !['MALE', 'FEMALE', 'OTHER', 'UNKNOWN'].includes(value.gender))) return 'Giới tính không hợp lệ.'
  const history = value.medicalHistory
  if (history !== null && (!isRecord(history) || (history.hasDiabetes !== null && typeof history.hasDiabetes !== 'boolean') || (history.hasHypertension !== null && typeof history.hasHypertension !== 'boolean') ||
    [history.notes, history.otherConditions].some(text => text !== null && (typeof text !== 'string' || text.length > 2000))))
    return 'Tiền sử bệnh cần khai báo rõ; ghi chú tối đa 2000 ký tự.'
  return null
}

function parseMedicalDetails(value: unknown): MedicalDetails {
  if (validateMedicalDetails(value)) invalidResponse()
  const details = value as MedicalDetails
  return { dateOfBirth: details.dateOfBirth, gender: details.gender, medicalHistory: details.medicalHistory === null ? null : {
    hasDiabetes: details.medicalHistory.hasDiabetes, hasHypertension: details.medicalHistory.hasHypertension,
    notes: details.medicalHistory.notes, otherConditions: details.medicalHistory.otherConditions,
  } }
}

function parseUserProfile(payload: unknown): UserProfile {
  if (
    !isRecord(payload) ||
    typeof payload.accountId !== 'string' ||
    !validBatchId(payload.accountId) ||
    typeof payload.displayName !== 'string' ||
    !payload.displayName.trim() ||
    typeof payload.profileVersion !== 'number' ||
    !Number.isInteger(payload.profileVersion) ||
    payload.profileVersion < 1
  ) {
    invalidResponse()
  }

  const patientId =
    payload.patientId == null
      ? null
      : typeof payload.patientId === 'string' && validBatchId(payload.patientId)
        ? payload.patientId
        : invalidResponse()

  const personalTenantId =
    payload.personalTenantId == null
      ? null
      : typeof payload.personalTenantId === 'string' && validBatchId(payload.personalTenantId)
        ? payload.personalTenantId
        : invalidResponse()

  return {
    accountId: payload.accountId,
    displayName: payload.displayName,
    phone: typeof payload.phone === 'string' ? payload.phone : null,
    patientId,
    personalTenantId,
    profileVersion: payload.profileVersion,
    email: typeof payload.email === 'string' ? payload.email : null,
    ...(payload.medicalDetails === undefined ? {} : { medicalDetails: payload.medicalDetails === null ? null : parseMedicalDetails(payload.medicalDetails) }),
  }
}

export function validateProfileDraft(displayName: string, phone: string): string | null {
  const cleanName = displayName.trim()
  if (!cleanName || cleanName.length > 120) {
    return 'Tên hiển thị phải có từ 1 đến 120 ký tự.'
  }

  const cleanPhone = phone.trim()
  if (cleanPhone.length > 0 && (cleanPhone.length > 32 || !PHONE_REGEX.test(cleanPhone))) {
    return 'Số điện thoại không hợp lệ (6–32 ký tự số hoặc +, -, khoảng trắng).'
  }

  return null
}

export async function getMyProfile(
  context: BackendContext,
  signal?: AbortSignal,
): Promise<UserProfile> {
  const response = await authorizedApiResponse('/api/v1/profiles/me', context, signal)
  if (response.status !== 200) invalidResponse()
  const payload: unknown = await response.json().catch(() => null)
  return parseUserProfile(payload)
}

/**
 * Updates only self-service fields with If-Match ETag.
 * Never includes roles, accountId, tenantId, or patientId to prevent mass-assignment.
 */
export async function updateMyProfile(
  context: BackendContext,
  input: UpdateMyProfileInput,
  signal?: AbortSignal,
): Promise<UserProfile> {
  const cleanName = input.displayName.trim()
  const cleanPhone = input.phone?.trim() ? input.phone.trim() : null
  const validationError = validateProfileDraft(cleanName, cleanPhone ?? '')
  if (validationError || (input.medicalDetails !== undefined && validateMedicalDetails(input.medicalDetails)) ||
    !Number.isInteger(input.expectedVersion) || input.expectedVersion < 1) {
    throw new AnalysisResultError(400, 'ERR_VALIDATION')
  }

  const response = await authorizedApiResponse(
    '/api/v1/profiles/me',
    context,
    signal,
    'PATCH',
    JSON.stringify({
      displayName: cleanName,
      phone: cleanPhone,
      ...(input.medicalDetails === undefined ? {} : { medicalDetails: parseMedicalDetails(input.medicalDetails) }),
    }),
    15_000,
    { 'If-Match': `"${input.expectedVersion}"` },
  )

  if (response.status !== 200) invalidResponse()
  const payload: unknown = await response.json().catch(() => null)
  if (input.medicalDetails !== undefined && (!isRecord(payload) || payload.medicalDetails === undefined)) invalidResponse()
  return parseUserProfile(payload)
}

export type PrivacyRequestKind = 'ACCESS_EXPORT' | 'ERASE'
export type PrivacyRequestStatus = 'PENDING' | 'PROCESSING' | 'COMPLETED' | 'PARTIAL' | 'REJECTED'

export type PrivacyReceipt = Readonly<{
  requestId: string
  status: PrivacyRequestStatus
  retentionReasons: readonly string[]
  statusUrl: string
}>

function parsePrivacyReceipt(payload: unknown): PrivacyReceipt {
  if (
    !isRecord(payload) ||
    typeof payload.requestId !== 'string' ||
    !validBatchId(payload.requestId) ||
    typeof payload.status !== 'string' ||
    !['PENDING', 'PROCESSING', 'COMPLETED', 'PARTIAL', 'REJECTED'].includes(payload.status) ||
    !Array.isArray(payload.retentionReasons) ||
    payload.retentionReasons.some((item) => typeof item !== 'string') ||
    typeof payload.statusUrl !== 'string'
  ) {
    invalidResponse()
  }

  return {
    requestId: payload.requestId,
    status: payload.status as PrivacyRequestStatus,
    retentionReasons: payload.retentionReasons as string[],
    statusUrl: payload.statusUrl,
  }
}

export async function createPrivacyRequest(
  context: BackendContext,
  kind: PrivacyRequestKind,
  reason: string,
  idempotencyKey?: string,
  signal?: AbortSignal,
): Promise<PrivacyReceipt> {
  const cleanReason = reason.trim()
  if (!cleanReason || cleanReason.length > 1000) {
    throw new AnalysisResultError(400, 'ERR_VALIDATION')
  }

  const headers: Record<string, string> = {}
  if (idempotencyKey?.trim()) {
    headers['Idempotency-Key'] = idempotencyKey.trim()
  }

  const response = await authorizedApiResponse(
    '/api/v1/privacy/requests',
    context,
    signal,
    'POST',
    JSON.stringify({ kind, reason: cleanReason }),
    15_000,
    headers,
  )
  if (response.status !== 202 && response.status !== 200) invalidResponse()
  const payload: unknown = await response.json().catch(() => null)
  return parsePrivacyReceipt(payload)
}

export async function getPrivacyRequest(
  context: BackendContext,
  requestId: string,
  signal?: AbortSignal,
): Promise<PrivacyReceipt> {
  if (!validBatchId(requestId)) {
    throw new AnalysisResultError(400, 'ERR_VALIDATION')
  }
  const response = await authorizedApiResponse(
    `/api/v1/privacy/requests/${encodeURIComponent(requestId)}`,
    context,
    signal,
  )
  if (response.status !== 200) invalidResponse()
  const payload: unknown = await response.json().catch(() => null)
  return parsePrivacyReceipt(payload)
}

export async function downloadPrivacyExport(
  context: BackendContext,
  requestId: string,
  signal?: AbortSignal,
): Promise<Blob> {
  if (!validBatchId(requestId)) {
    throw new AnalysisResultError(400, 'ERR_VALIDATION')
  }
  const response = await authorizedApiResponse(
    `/api/v1/privacy/requests/${encodeURIComponent(requestId)}/export`,
    context,
    signal,
  )
  if (response.status !== 200) invalidResponse()
  return response.blob()
}
