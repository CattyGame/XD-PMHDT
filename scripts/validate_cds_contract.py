"""Validate additive CDS contracts and optional serialized runtime DTO evidence."""
import argparse
import copy
import json
from pathlib import Path
import yaml
from jsonschema import Draft202012Validator, RefResolver
from openapi_schema_validator import OAS30Validator
from openapi_spec_validator import validate

ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--samples', type=Path)
    args = parser.parse_args()
    for name in ('analysis-openapi.yaml', 'analysis-openapi-0.9.yaml', 'doctor-review-openapi.yaml'):
        path = ROOT / 'contracts' / name
        document = yaml.safe_load(path.read_text(encoding='utf-8'))
        validate(document, base_uri=path.as_uri())
    path = ROOT / 'contracts/analysis-openapi-0.9.yaml'
    current = yaml.safe_load(path.read_text(encoding='utf-8'))
    resolver = RefResolver(base_uri=path.as_uri(), referrer=current)
    schemas = current['components']['schemas']
    review = OAS30Validator(schemas['ReviewRequest'], resolver=resolver)
    clinical = dict(drFinding='UNDETERMINED', conclusion='Synthetic software finding',
                    recommendation='Synthetic follow-up', aiResultVersion=1, cdsVersion='aura-cds-dr-v1')
    correction = dict(isApproved=False, baseVersion=0, reason='Synthetic correction', clinicalReview=clinical)
    review.validate(correction)
    review.validate(dict(isApproved=False, baseVersion=0, reason='Legacy correction', correctedRiskLevel='HIGH'))
    assert not review.is_valid(dict(isApproved=False, baseVersion=0, reason='No correction data'))
    invalid = copy.deepcopy(correction)
    invalid['clinicalReview']['drFinding'] = 'LOW'
    assert not review.is_valid(invalid)
    strict = json.loads((ROOT / 'contracts/clinical-decision-support.schema.json').read_text(encoding='utf-8'))
    Draft202012Validator.check_schema(strict)
    context = Draft202012Validator({'$ref':'#/$defs/ClinicalContext','$defs':strict['$defs']})
    context.validate({'history':'Synthetic physician history','examFindings':'Synthetic examination'})
    assert not context.is_valid({'history':'x'*2001})
    assert not context.is_valid({'history':'bad\0text'})
    support = Draft202012Validator({'$ref': '#/$defs/DecisionSupport', '$defs': strict['$defs']})
    systemic_review = Draft202012Validator({'$ref': '#/$defs/SystemicReview', '$defs': strict['$defs']})
    systemic = dict(version='aura-cds-systemic-v1', modelVersion='aura-systemic-findings-linear-v1',
        modelSha256='867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d',
        findings=[dict(label=label,decision='NOT_ASSESSED') for label in
            ('odir_h_label','hypertension','coronary_artery_disease','stroke_history')])
    systemic_review.validate(systemic)
    review.validate({**correction,'clinicalReview':{**clinical,'systemicReview':systemic}})
    for mutate in ('duplicate','model','conclusion'):
        invalid = copy.deepcopy(systemic)
        if mutate == 'duplicate': invalid['findings'][1] = invalid['findings'][0]
        elif mutate == 'model': invalid['modelSha256'] = '0' * 64
        else: invalid['findings'][0]['decision'] = 'ADJUSTED'
        assert not systemic_review.is_valid(invalid), mutate
    count = 0
    if args.samples:
        for sample in json.loads(args.samples.read_text(encoding='utf-8')):
            OAS30Validator(schemas[sample['schema']], resolver=resolver).validate(sample['value'])
            value = sample['value']
            result = value if sample['schema'] == 'AnalysisResult' else value.get('result')
            if isinstance(result, dict) and result.get('decisionSupport'):
                support.validate(result['decisionSupport'])
                invalid = copy.deepcopy(result['decisionSupport'])
                invalid.update(clinicalRiskAvailable=True, clinicalRiskLevel='LOW')
                assert not support.is_valid(invalid)
            count += 1
    print(f'PASS: three OpenAPI specs, DR/systemic CDS schemas, correction guards, runtime DTO samples={count}')


if __name__ == '__main__':
    main()
