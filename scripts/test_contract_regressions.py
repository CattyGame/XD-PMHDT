"""Current nullable responses and cross-service fixtures must remain verifiable."""
import json
import unittest
import warnings
from pathlib import Path

import yaml
from jsonschema import FormatChecker, RefResolver
from openapi_schema_validator import OAS30Validator

ROOT = Path(__file__).resolve().parents[1]


class ContractRegressions(unittest.TestCase):
    def test_optional_ai_objects_allow_null_without_accepting_invalid_objects(self):
        for name in ('ai_service_openapi.yaml', 'ai_service_openapi.json'):
            doc = yaml.safe_load((ROOT / 'contracts' / name).read_text(encoding='utf-8-sig'))
            with warnings.catch_warnings():
                warnings.simplefilter('ignore', DeprecationWarning)
                resolver = RefResolver.from_schema(doc)
            response = doc['components']['schemas']['AnalysisResponse']['properties']
            for field in ('risk_assessment', 'segmentation'):
                validator = OAS30Validator(response[field], resolver=resolver)
                validator.validate(None)
                for invalid in ({}, {'arbitrary': True}, 0, 'unavailable'):
                    self.assertFalse(validator.is_valid(invalid), (name, field, invalid))

    def test_profile_fixtures_use_profile_schemas_and_real_uuid_syntax(self):
        doc = yaml.safe_load((ROOT / 'contracts/profile-openapi.yaml').read_text(encoding='utf-8-sig'))
        with warnings.catch_warnings():
            warnings.simplefilter('ignore', DeprecationWarning)
            resolver = RefResolver.from_schema(doc)
        for name, schema in (
            ('clinic-membership-add-201.json', 'ClinicMembershipDto'),
            ('clinic-membership-add-request.json', 'AddClinicMemberRequest'),
            ('clinic-membership-list-200.json', 'ClinicMemberListResponse'),
        ):
            value = json.loads((ROOT / 'contracts/examples' / name).read_text(encoding='utf-8-sig'))
            validator = OAS30Validator(doc['components']['schemas'][schema], resolver=resolver,
                                       format_checker=FormatChecker())
            validator.validate(value)
            if schema == 'ClinicMembershipDto':
                value['membershipId'] = 'm1111111-0000-0000-0000-000000000003'
                self.assertFalse(validator.is_valid(value))


if __name__ == '__main__':
    unittest.main()
