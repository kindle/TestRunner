from attributes import description, ignore, owner, priority


class TestFunctional:
    @owner("Bailin")
    @priority(0)
    @description("Tests that integer addition returns the expected sum.")
    def test_addition_returns_sum(self):
        assert 2 + 2 == 4

    @owner("Bailin")
    @priority(1)
    @description("Tests that string comparison returns equal.")
    def test_string_comparison_returns_equal(self):
        assert "zero" + "curve" == "zerocurve"

    @owner("Bailin")
    @priority(2)
    @description("Tests an intentional failure scenario.")
    def test_intentional_failure_returns_failure(self):
        assert 2 + 2 == 5

    @owner("Bailin")
    @priority(2)
    @description("Shows an ignored test.")
    @ignore("Example of an ignored test.")
    def test_ignored(self):
        pass
