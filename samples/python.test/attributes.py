"""Short names for the test attributes shown by TestRunner, for example @owner("Bailin")."""
import pytest

owner = pytest.mark.owner
priority = pytest.mark.priority
description = pytest.mark.description
custom_property = pytest.mark.custom_property
ignore = pytest.mark.skip
