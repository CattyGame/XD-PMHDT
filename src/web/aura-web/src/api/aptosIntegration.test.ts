import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { parseAnalysis } from './analysisResult'

// Actual Docker -> .NET REST projection artifacts are optional local evidence, never fixtures posing as patients.
const directory = process.env.AURA_TEST_APTOS_REPLAY_DIR
const rolloutDirectory = process.env.AURA_TEST_RESNET34_ROLLOUT_DIR

describe.skipIf(!rolloutDirectory)('Current rollout stored REST compatibility', () => {
  it.each(['legacy_hrf', 'aptos_a'])('reads %s with its original model and geometry', (profile) => {
    const wire = JSON.parse(readFileSync(join(rolloutDirectory!, `${profile}-rest.json`), 'utf8'))
    const parsed = parseAnalysis(wire, wire.analysisId)
    expect(parsed.processingStatus).toBe('COMPLETED')
    expect(parsed.result?.isMock).toBe(false)
    expect(parsed.result?.riskAvailable).toBe(false)
    expect(parsed.result?.riskScore).toBeNull()
    expect(parsed.result?.research?.dr.gradcam_geometry).toBe(
      profile === 'aptos_a' ? 'FUNDUS_FOV_PAD_384_V1' : 'IMAGENET_CENTER_CROP_224')
    expect(parsed.result?.research?.dr.checkpoint_sha256).toBe(profile === 'aptos_a'
      ? '25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494'
      : 'fa7a72d4019d340de5a92c2ed94a4194f7a8acb38c1cc203f26a9d0dedc01bab')
  })
})
describe.skipIf(!directory)('Actual APTOS/HRF wire replay', () => {
  it.each(['hrf', 'aptos_a', 'hrf_rollback'])('parses %s without losing model identity or inventing risk/AVR', (profile) => {
    const wire = JSON.parse(readFileSync(join(directory!, `${profile}-rest.json`), 'utf8'))
    const parsed = parseAnalysis(wire, wire.analysisId)
    expect(parsed.processingStatus).toBe('COMPLETED')
    expect(parsed.result?.isMock).toBe(false)
    expect(parsed.result?.riskAvailable).toBe(false)
    expect(parsed.result?.riskScore).toBeNull()
    expect(parsed.result?.metrics.avRatio).toBeNull()
    expect(parsed.result?.research?.avr.unavailable_reason).toBe('INSUFFICIENT_SIX_VESSEL_SETS')
    expect(parsed.result?.research?.dr.gradcam_geometry).toBe(
      profile === 'aptos_a' ? 'FUNDUS_FOV_PAD_384_V1' : 'IMAGENET_CENTER_CROP_224')
    expect(parsed.result?.research?.dr.checkpoint_sha256).toBe(profile === 'aptos_a'
      ? '25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494'
      : 'fa7a72d4019d340de5a92c2ed94a4194f7a8acb38c1cc203f26a9d0dedc01bab')
  })
})
