# tpms
The Test Pass Management System (TPMS) is an AI-assisted automated testing platform designed to streamline the entire software testing lifecycle, from test case creation to execution, reporting, and notification.

## Python tests

**Load Test Bits...** opens a Python project by its `pytest.ini` (choose *Python Project* in the file dialog) and loads
the tests in that folder and its subfolders. `samples/python.test` is an example project. A single `.py` file can be
opened as well.

Install Python and pytest 7 or later on every machine that loads or runs Python tests, including clients:
`python -m pip install "pytest>=7.0"`. TestRunner uses the first `python.exe` on `PATH`, or `py.exe` if there is none.

Copy `samples/python.test/attributes.py` and `pytest.ini` into a project to use the short attribute names:

```python
from attributes import description, owner, priority

@owner("Bailin")
@priority(1)
@description("Tests that integer addition returns the expected sum.")
def test_addition_returns_sum():
    assert 2 + 2 == 4
```

| Python | C# |
| --- | --- |
| `@owner("Bailin")` | `[Owner("Bailin")]` |
| `@priority(1)` | `[Priority(1)]` |
| `@description("...")` | `[Description("...")]` |
| `@custom_property("name", "value")` | `[TestProperty("name", "value")]` |
| `@ignore("reason")` | `[Ignore]` |

They are aliases of pytest markers, so `@pytest.mark.owner("Bailin")` works too.

- pytest's naming rules apply: by default, test files are named `test_*.py` or `*_test.py`, classes `Test*`, and
  functions `test*`.
- Discovery imports every test file. If one cannot be imported, nothing is loaded and the log shows the error.
- Each parameter set of a parametrized test is a separate test. `pytest.skip()` during a test is reported as NotExecuted.
- As with DLLs, the whole folder is copied and sent to clients. Keep helper modules inside it, and keep virtual
  environments outside it.
- Lines printed with the prefix `[TPMS-LOG] ` appear live in the log.
- `Python\tpms_pytest_plugin.py` must be deployed beside the TestRunner executable; the build copies it there.
