import type { BackendContext } from './backendContext'
import { authorizedApiResponse, AnalysisResultError } from './analysisResult'
import { validBatchId } from './batchProgress'

export type ClinicAssignment = Readonly<{
  assignmentId: string; clinicId: string; patientId: string; doctorId: string; doctorName: string
  status: 'ACTIVE'; analysisId: string | null
}>
function invalid(): never { throw new AnalysisResultError(502, 'ERR_INVALID_RESPONSE') }
function ids(...values: string[]) {
  if (!values.every(validBatchId)) throw new AnalysisResultError(400, 'ERR_INVALID_ID')
}
function parse(value: unknown, clinic: string, patient: string): ClinicAssignment {
  if (!value || typeof value !== 'object') invalid()
  const row = value as Record<string, unknown>
  if (row.clinicId !== clinic || row.patientId !== patient || row.status !== 'ACTIVE' ||
      typeof row.assignmentId !== 'string' || !validBatchId(row.assignmentId) ||
      typeof row.doctorId !== 'string' || !validBatchId(row.doctorId) || typeof row.doctorName !== 'string' ||
      !(row.analysisId == null || typeof row.analysisId === 'string' && validBatchId(row.analysisId))) invalid()
  return { assignmentId: row.assignmentId, clinicId: clinic, patientId: patient,
    doctorId: row.doctorId, doctorName: row.doctorName, status: 'ACTIVE', analysisId: row.analysisId as string | null ?? null }
}
export async function getPatientAssignments(context: BackendContext, clinic: string, patient: string, signal?: AbortSignal) {
  ids(clinic, patient)
  const query = new URLSearchParams({ patientId: patient, status: 'ACTIVE' })
  const response = await authorizedApiResponse(`/api/v1/clinics/${clinic}/assignments?${query}`, context, signal)
  const value: unknown = await response.json().catch(() => null)
  if (!value || typeof value !== 'object' || !('clinicId' in value) || value.clinicId !== clinic ||
      !('items' in value) || !Array.isArray(value.items)) invalid()
  const rows = value.items.map(row => parse(row, clinic, patient))
  if (new Set(rows.map(row => row.assignmentId)).size !== rows.length) invalid()
  return rows
}
export async function assignPatientDoctor(context: BackendContext, clinic: string, patient: string, doctor: string, signal?: AbortSignal) {
  ids(clinic, patient, doctor)
  const response = await authorizedApiResponse(`/api/v1/clinics/${clinic}/assignments`, context, signal, 'POST',
    JSON.stringify({ doctorId: doctor, patientId: patient }))
  const row = parse(await response.json().catch(() => null), clinic, patient)
  if (row.doctorId !== doctor || row.analysisId !== null) invalid()
  return row
}
export async function revokePatientAssignment(context: BackendContext, clinic: string, assignment: string, signal?: AbortSignal) {
  ids(clinic, assignment)
  const response = await authorizedApiResponse(`/api/v1/clinics/${clinic}/assignments/${assignment}`, context, signal, 'DELETE')
  if (response.status !== 204) invalid()
}
export async function transferPatientAssignment(context: BackendContext, clinic: string, patient: string,
  assignment: string, doctor: string, signal?: AbortSignal) {
  ids(clinic, patient, assignment, doctor)
  const response = await authorizedApiResponse(`/api/v1/clinics/${clinic}/assignments/${assignment}/transfer`, context, signal, 'POST',
    JSON.stringify({ newDoctorId: doctor }))
  const row = parse(await response.json().catch(() => null), clinic, patient)
  if (row.doctorId !== doctor) invalid()
  return row
}
