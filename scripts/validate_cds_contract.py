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
    support = Draft202012Validator({'$ref': '#/$defs/DecisionSupport', '$defs': strict['$defs']})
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
    print(f'PASS: three OpenAPI specs, CDS schema, correction guards, runtime DTO samples={count}')


if __name__ == '__main__':
    main()
