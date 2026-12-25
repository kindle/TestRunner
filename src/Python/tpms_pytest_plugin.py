"""pytest plugin that lets TestRunner discover tests and read the result of the test it runs.

TestRunner loads it with "-p tpms_pytest_plugin" and sets either:
  TPMS_DISCOVERY_FILE                 write the collected tests and their markers to this XML file
  TPMS_TEST_ID and TPMS_RESULT_FILE   run only this test and write its result to this .trx file
"""
import os
import platform
import re
import uuid
import xml.etree.ElementTree as ET
from datetime import datetime

import pytest

DISCOVERY_FILE = os.environ.get("TPMS_DISCOVERY_FILE")
TEST_ID = os.environ.get("TPMS_TEST_ID")
RESULT_FILE = os.environ.get("TPMS_RESULT_FILE")

MARKERS = (
    "owner(name): test owner",
    "priority(value): test priority, an integer",
    "description(text): test description",
    "custom_property(name, value): custom test property",
)

ILLEGAL_XML_CHARACTERS = re.compile("[^\t\n\r\x20-\ud7ff\ue000-\ufffd\U00010000-\U0010ffff]")

project_directory = None
selected_items = []
reports = []
start_time = None


def pytest_configure(config):
    global project_directory
    project_directory = config.invocation_params.dir
    for marker in MARKERS:
        config.addinivalue_line("markers", marker)


def pytest_ignore_collect(collection_path):
    # Running one test must not import the other test files of the project.
    if TEST_ID and collection_path.suffix == ".py" and collection_path.name != "__init__.py":
        if not TEST_ID.startswith(get_module_id(collection_path) + "."):
            return True
    return None


@pytest.hookimpl(trylast=True)
def pytest_collection_modifyitems(items):
    if TEST_ID:
        items[:] = [item for item in items if get_id(item) == TEST_ID]
        selected_items[:] = items


def pytest_collection_finish(session):
    if DISCOVERY_FILE:
        write_discovery(session.items)


def pytest_runtest_logstart():
    global start_time
    start_time = datetime.now().astimezone()
    reports.clear()


def pytest_runtest_logreport(report):
    reports.append(report)


def pytest_runtest_logfinish():
    if RESULT_FILE:
        write_trx(selected_items[0])


def to_text(value):
    return ILLEGAL_XML_CHARACTERS.sub("?", str(value))


def get_module_id(path):
    relative_path = os.path.relpath(path, project_directory)
    return to_text(os.path.splitext(relative_path)[0].replace(os.sep, "."))


def get_id(item):
    """Return folders.module.Class.test[parameters], the counterpart of a C# fully qualified name."""
    classes = [node.name for node in item.listchain() if isinstance(node, pytest.Class)]
    return ".".join([get_module_id(item.path)] + [to_text(name) for name in classes + [item.name]])


def get_marker_value(item, name):
    marker = item.get_closest_marker(name)
    return to_text(marker.args[0]) if marker and marker.args else None


def add_element(parent, tag, **attributes):
    return ET.SubElement(parent, tag, {k: v for k, v in attributes.items() if v is not None})


def write_xml(root, path):
    ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)


def write_discovery(items):
    root = ET.Element("tests")
    for item in items:
        description = get_marker_value(item, "description")
        test = add_element(
            root,
            "test",
            name=to_text(item.name),
            id=get_id(item),
            owner=get_marker_value(item, "owner"),
            priority=get_marker_value(item, "priority"),
            description=" ".join(description.split()) if description else None,
            ignore="true" if item.get_closest_marker("skip") else "false",
        )
        properties = {}
        for marker in item.iter_markers("custom_property"):
            # Markers are ordered from the test outwards, so a test overrides its class and module.
            name, value = marker.args
            properties.setdefault(to_text(name), to_text(value))
        for name, value in properties.items():
            add_element(test, "property", name=name, value=value)
    write_xml(root, DISCOVERY_FILE)


def get_outcome():
    """Return the .trx outcome with the message and stack trace explaining it."""
    failures = [report for report in reports if report.failed]
    if failures:
        messages = []
        for report in failures:
            crash = getattr(report.longrepr, "reprcrash", None)
            messages.append(crash.message if crash else report.longreprtext)
        return "Failed", "\n".join(messages), "\n".join(report.longreprtext for report in failures)

    if any(report.when == "call" and report.passed for report in reports):
        return "Passed", "", ""

    skipped = next(report for report in reports if report.skipped)
    if hasattr(skipped, "wasxfail"):
        return "NotExecuted", "Expected failure: " + skipped.wasxfail, ""
    return "NotExecuted", skipped.longrepr[2], ""


def write_trx(item):
    outcome, message, stack_trace = get_outcome()
    end_time = datetime.now().astimezone()
    unit_test_id = str(uuid.uuid4())

    # XmlHelper removes exactly this namespace declaration before it queries the file.
    root = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
    add_element(root, "Times", start=start_time.isoformat(), finish=end_time.isoformat())
    result = add_element(
        add_element(root, "Results"),
        "UnitTestResult",
        testId=unit_test_id,
        testName=to_text(item.name),
        computerName=platform.node(),
        duration=str(end_time - start_time),
        startTime=start_time.isoformat(),
        endTime=end_time.isoformat(),
        outcome=outcome,
    )
    output = add_element(result, "Output")
    # Every report contains the output captured so far, so the last one has all of it.
    last = reports[-1]
    add_element(output, "StdOut").text = to_text(last.capstdout + last.capstderr + last.caplog)
    if message:
        error_info = add_element(output, "ErrorInfo")
        add_element(error_info, "Message").text = to_text(message)
        add_element(error_info, "StackTrace").text = to_text(stack_trace)

    unit_test = add_element(
        add_element(root, "TestDefinitions"),
        "UnitTest",
        id=unit_test_id,
        name=to_text(item.name),
        priority=get_marker_value(item, "priority"),
    )
    owner = get_marker_value(item, "owner")
    if owner:
        add_element(add_element(unit_test, "Owners"), "Owner", name=owner)
    write_xml(root, RESULT_FILE)
