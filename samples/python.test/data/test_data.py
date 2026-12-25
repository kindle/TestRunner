import csv
import json
from pathlib import Path

from attributes import custom_property, description, owner, priority

PRICES_FILE = Path(__file__).parent / "prices.csv"


def read_prices():
    with PRICES_FILE.open(newline="") as file:
        return list(csv.DictReader(file))


class TestData:
    @owner("Bailin")
    @priority(0)
    @description("Checks that the sample price file contains every expected RIC.")
    @custom_property("Category", "Completeness")
    def test_price_file_contains_expected_rics(self):
        assert [row["ric"] for row in read_prices()] == ["RIC1", "RIC2", "RIC3"]

    @owner("Bailin")
    @priority(1)
    @description("Checks that no bid price is higher than its ask price.")
    @custom_property("Category", "Quality")
    def test_bid_is_not_higher_than_ask(self):
        crossed = [row["ric"] for row in read_prices() if float(row["bid"]) > float(row["ask"])]
        assert crossed == []

    @owner("Bailin")
    @priority(1)
    @description("Checks that prices are unchanged after a JSON round trip.")
    @custom_property("Category", "Conversion")
    def test_prices_survive_json_round_trip(self):
        prices = read_prices()
        assert json.loads(json.dumps(prices)) == prices
