# In-engine tests that repeated a Core rule (issue #86, 0021 R7, AC9)

Rule (Kieron, 16 Dec 2026): Godot tests cover the presenter and the mouse or controller; game logic is written and tested in Core only. For each
candidate in issue #86 the in-engine test was read and its Core counterpart found (none had to be written first: each Core test below already
asserts the same rule). Where the in-engine test also showed something on screen that another in-engine test covers, it was removed; the kept
in-engine tests are listed after the table, each with its reason. `tools/tests/repeats_test.sh` fails when a listed test still exists in
`tests/Game` or a named Core test does not.

| Removed in-engine test | Core test that proves the same rule | Issue #86 candidate |
|---|---|---|
| `HandBackTest.A_working_card_fitted_but_never_powered_on_since_is_refused_as_not_working_and_the_marks_say_what_is_missing` | `JobTests.A_working_card_fitted_but_never_powered_on_since_is_refused_for_the_picture`; `JobTests.A_card_swapped_after_an_earlier_boot_is_refused_until_the_machine_has_booted_again` (added by the mutation run) | HandBackTest: never powered on since the card was fitted |
| `HandBackTest.During_the_first_start_up_delay_the_button_is_refused_and_after_the_checks_it_pays` | `JobTests.A_newly_fitted_working_card_is_refused_during_its_first_delay_and_paid_once_the_checks_have_booted_it` | HandBackTest: refused during the first delay |
| `HandBackTest.A_machine_that_booted_earlier_is_handed_back_during_a_later_delay` | `JobTests.A_machine_that_booted_earlier_can_be_handed_back_during_a_later_delay` | HandBackTest: handed back during a later delay |
| `GuardsTest.Handing_back_with_the_power_off_and_the_working_card_unscrewed_is_refused_the_same_way` | `JobTests.A_working_card_seated_but_not_screwed_in_boots_but_is_not_secure_so_it_counts_as_left_undone` | GuardsTest: the two hand back cases (the unscrewed card) |
| `GuardsTest.Fitting_the_card_with_the_power_on_is_refused_the_card_is_not_seated_and_it_goes_back_to_the_bench` | `CardCarryTests.Fitting_with_the_power_on_is_refused_and_the_card_goes_back_to_the_rest_spot`; `MachineTests.Fitting_with_the_power_on_is_refused` | GuardsTest: pulling or fitting with the power on |
| `GuardsTest.A_drag_on_a_card_resting_on_the_bench_with_a_tool_in_hand_says_to_pick_the_hand_too` | `CardGuardTests.A_tool_in_hand_refuses_the_card_it_could_reach` | GuardsTest: a tool in hand, in three places |
| `GuardsTest.A_drag_on_a_card_lying_in_the_parts_box_with_a_tool_in_hand_says_to_pick_the_hand_too` | `CardGuardTests.A_tool_in_hand_refuses_the_card_it_could_reach` | GuardsTest: a tool in hand, in three places |
| `StockTest.With_less_money_than_the_price_taking_is_refused_with_its_reason_and_nothing_changes` | `StockTests.Too_little_money_is_refused_and_nothing_changes` | StockTest: too little money |
| `StockTest.A_second_take_while_the_bought_card_still_rests_is_refused_as_no_room_and_takes_no_money` | `StockTests.A_card_on_the_rest_place_refuses_before_any_money_is_taken` | StockTest: no room |
| `StockTest.Taking_the_card_works_while_the_dead_card_lies_in_the_parts_box` | `StockTests.A_card_in_the_parts_box_does_not_stop_the_card_being_taken` | StockTest: taking a card while one lies in the box |
| `CardFitTest.A_seated_but_unscrewed_card_boots_with_a_picture_and_screwing_it_in_keeps_the_result` | `MotherboardTests.A_working_card_seated_but_not_screwed_boots_with_a_picture`; `MachineTests.The_last_result_survives_the_bracket_screw_going_out_and_in` | CardFitTest: a seated but unscrewed card |
| `PowerTest.Switching_off_during_the_delay_stops_the_fan_and_nothing_sounds_afterwards_and_switching_on_again_waits_a_full_delay` | `MachineTests.Switching_off_during_the_delay_stops_the_signs_at_once_and_no_check_ever_comes`; `MachineTests.Switching_on_again_after_a_cancel_needs_a_full_new_delay` | PowerTest: switching off during the delay |
| `CoverTest.A_drag_on_the_cover_with_one_screw_still_in_is_just_as_locked` | `CoverStateTests.While_a_screw_is_in_the_cover_does_not_move` | CoverTest: locked with one screw in |
| `PartsBoxTest.A_card_in_the_box_dragged_to_the_bin_is_gone` | `CardCarryTests.A_card_lifted_from_the_box_and_dropped_on_the_bin_is_gone` | PartsBoxTest: where a dropped card goes |
| `PartsBoxTest.A_card_let_go_elsewhere_goes_to_the_box_and_taking_the_card_then_succeeds` | `CardCarryTests.A_card_lifted_from_the_slot_and_dropped_elsewhere_goes_to_the_box_and_not_the_rest_place`; `StockTests.A_card_in_the_parts_box_does_not_stop_the_card_being_taken` | PartsBoxTest: where a dropped card goes |

## Kept in the engine, with the reason

Each of these has a Core counterpart too, and stays because it shows the result on screen or through the mouse (one per path between the screen and Core):

- `HandBackTest.Handing_back_a_booted_machine_pays_the_job_closes_the_ticket_and_cannot_be_done_twice`: the click on Hand back reaches Core, the money, the ticket and its marks show the result.
- `HandBackTest.R9_a_working_card_left_unscrewed_in_a_closed_case_is_refused_with_a_left_undone_reply_and_nothing_is_paid`: the customer's reply is shown on the message line.
- `GuardsTest.Pulling_the_card_with_the_power_on_is_refused_and_the_card_stays_in_its_slot`: a refusal shown on the message line after a drag.
- `GuardsTest.A_drag_on_the_card_with_a_tool_in_hand_moves_nothing_and_says_to_pick_the_hand`: the guard's message for a drag with a tool in hand.
- `StockTest.A_second_take_with_too_little_money_left_is_refused_with_that_reason_and_takes_nothing`: the Take button shows the refusal.
- `PartsBoxTest.A_card_in_the_box_dragged_to_the_slot_is_seated_the_box_is_empty_and_its_screw_fits_it`: the drag out of the box and the screw hold on the seated card.
- `CardFitTest`'s other tests and `PowerTest`'s real-delay tests: the mouse paths (card fit, power switch) of the AC5 set.

## Mutation run (issue #86 step 3), 17 Dec 2026

For each row a small mutation was made in `src/Core`, only the named Core test(s) were run with `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter ...`,
and the code was restored with `git checkout -- src/Core` (no mutation was committed). Every row's Core test fails on its mutation.

| Row (removed test) | Mutation in `src/Core` | Core test that failed |
|---|---|---|
| HandBackTest: never powered on since the card was fitted | `Machine.OnCardChanged` no longer clears the booted and picture flags | `JobTests.A_card_swapped_after_an_earlier_boot_is_refused_until_the_machine_has_booted_again` (new, see below) |
| HandBackTest: refused during the first delay | `Machine.PowerOn` sets booted and picture at once | `JobTests.A_newly_fitted_working_card_is_refused_during_its_first_delay_and_paid_once_the_checks_have_booted_it` |
| HandBackTest: handed back during a later delay | `Machine.PowerOn` clears the earlier boot result | `JobTests.A_machine_that_booted_earlier_can_be_handed_back_during_a_later_delay` |
| GuardsTest: the unscrewed card | `HandBackFacts.From`: card secure is `true` | `JobTests.A_working_card_seated_but_not_screwed_in_boots_but_is_not_secure_so_it_counts_as_left_undone` |
| GuardsTest: fitting with the power on | `Machine.TryFit` ignores the power | `MachineTests.Fitting_with_the_power_on_is_refused`, `CardCarryTests.Fitting_with_the_power_on_is_refused_and_the_card_goes_back_to_the_rest_spot` |
| GuardsTest: a tool in hand (both rows) | `CardGuard.GuardPress` returns null | `CardGuardTests.A_tool_in_hand_refuses_the_card_it_could_reach` (5 cases failed) |
| StockTest: too little money | `Wallet.TryDeduct` never refuses (`price > Money && Money < 0`) | `StockTests.Too_little_money_is_refused_and_nothing_changes` |
| StockTest: no room | `Stock.TryTake` no longer refuses a full rest place | `StockTests.A_card_on_the_rest_place_refuses_before_any_money_is_taken` |
| StockTest: a card in the box | `Shop`: a card put in the box also fills the rest place | `StockTests.A_card_in_the_parts_box_does_not_stop_the_card_being_taken` |
| CardFitTest: seated but unscrewed | `IsaSlot.Answer` answers only for a screwed card; and `TryUnscrew` raises `CardChanged` | `MotherboardTests.A_working_card_seated_but_not_screwed_boots_with_a_picture`; `MachineTests.The_last_result_survives_the_bracket_screw_going_out_and_in` |
| PowerTest: switching off during the delay | `Machine.Advance` keeps counting after power off; and the elapsed delay is never reset | `MachineTests.Switching_off_during_the_delay_stops_the_signs_at_once_and_no_check_ever_comes`; `MachineTests.Switching_on_again_after_a_cancel_needs_a_full_new_delay` |
| CoverTest: locked with one screw in | `CoverState.Drag` moves a locked cover | `CoverStateTests.While_a_screw_is_in_the_cover_does_not_move` (3 cases failed) |
| PartsBoxTest: dropped on the bin | `CardCarry.Drop` on the bin puts the card in the box | `CardCarryTests.A_card_lifted_from_the_box_and_dropped_on_the_bin_is_gone` |
| PartsBoxTest: let go elsewhere | `CardCarry.Drop` elsewhere always goes to the rest place | `CardCarryTests.A_card_lifted_from_the_slot_and_dropped_elsewhere_goes_to_the_box_and_not_the_rest_place` |

One counterpart was weak: with `Machine.OnCardChanged` no longer clearing the flags, the old counterpart for the first row
(`JobTests.A_working_card_fitted_but_never_powered_on_since_is_refused_for_the_picture`) still passed, because its machine had never booted. The new
`JobTests.A_card_swapped_after_an_earlier_boot_is_refused_until_the_machine_has_booted_again` boots first, then swaps the card, and fails on that mutation.
