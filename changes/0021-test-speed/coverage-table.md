# Coverage table: every in-engine test removed, merged or moved (0021 R2, AC2)

No check is lost: each test that is gone from `tests/Game` (Frames excluded) since `main` is listed with the test that covers it now.
`tools/tests/coverage_table_test.sh` fails for a test that is gone and not listed, for a listed test that still exists, and for a covering test that does not exist.
The first group is the repeats of issue #86 (details and the tests kept in `repeats.md`); the second is the shipped-file checks moved to core in M3.
Tests that were not removed but start at their state (`StartAt.*`, `start-states.md`) or run at the fast clock (`trial.md`) check what they checked before.

| Removed or moved test | Covered now by | Why |
|---|---|---|
| `HandBackTest.A_working_card_fitted_but_never_powered_on_since_is_refused_as_not_working_and_the_marks_say_what_is_missing` | `JobTests.A_working_card_fitted_but_never_powered_on_since_is_refused_for_the_picture` | #86: repeated a Core rule |
| `HandBackTest.During_the_first_start_up_delay_the_button_is_refused_and_after_the_checks_it_pays` | `JobTests.A_newly_fitted_working_card_is_refused_during_its_first_delay_and_paid_once_the_checks_have_booted_it` | #86: repeated a Core rule |
| `HandBackTest.A_machine_that_booted_earlier_is_handed_back_during_a_later_delay` | `JobTests.A_machine_that_booted_earlier_can_be_handed_back_during_a_later_delay` | #86: repeated a Core rule |
| `GuardsTest.Handing_back_with_the_power_off_and_the_working_card_unscrewed_is_refused_the_same_way` | `JobTests.A_working_card_seated_but_not_screwed_in_boots_but_is_not_secure_so_it_counts_as_left_undone` | #86: repeated a Core rule |
| `GuardsTest.Fitting_the_card_with_the_power_on_is_refused_the_card_is_not_seated_and_it_goes_back_to_the_bench` | `CardCarryTests.Fitting_with_the_power_on_is_refused_and_the_card_goes_back_to_the_rest_spot`; `MachineTests.Fitting_with_the_power_on_is_refused` | #86: repeated a Core rule |
| `GuardsTest.A_drag_on_a_card_resting_on_the_bench_with_a_tool_in_hand_says_to_pick_the_hand_too` | `CardGuardTests.A_tool_in_hand_refuses_the_card_it_could_reach` | #86: repeated a Core rule |
| `GuardsTest.A_drag_on_a_card_lying_in_the_parts_box_with_a_tool_in_hand_says_to_pick_the_hand_too` | `CardGuardTests.A_tool_in_hand_refuses_the_card_it_could_reach` | #86: repeated a Core rule |
| `StockTest.With_less_money_than_the_price_taking_is_refused_with_its_reason_and_nothing_changes` | `StockTests.Too_little_money_is_refused_and_nothing_changes` | #86: repeated a Core rule |
| `StockTest.A_second_take_while_the_bought_card_still_rests_is_refused_as_no_room_and_takes_no_money` | `StockTests.A_card_on_the_rest_place_refuses_before_any_money_is_taken` | #86: repeated a Core rule |
| `StockTest.Taking_the_card_works_while_the_dead_card_lies_in_the_parts_box` | `StockTests.A_card_in_the_parts_box_does_not_stop_the_card_being_taken` | #86: repeated a Core rule |
| `CardFitTest.A_seated_but_unscrewed_card_boots_with_a_picture_and_screwing_it_in_keeps_the_result` | `MachineTests.A_working_card_seated_but_not_screwed_boots_with_a_picture`; `MachineTests.The_last_result_survives_the_bracket_screw_going_out_and_in` | #86: repeated a Core rule |
| `PowerTest.Switching_off_during_the_delay_stops_the_fan_and_nothing_sounds_afterwards_and_switching_on_again_waits_a_full_delay` | `MachineTests.Switching_off_during_the_delay_stops_the_signs_at_once_and_no_check_ever_comes`; `MachineTests.Switching_on_again_after_a_cancel_needs_a_full_new_delay` | #86: repeated a Core rule |
| `CoverTest.A_drag_on_the_cover_with_one_screw_still_in_is_just_as_locked` | `CoverStateTests.While_a_screw_is_in_the_cover_does_not_move` | #86: repeated a Core rule |
| `PartsBoxTest.A_card_in_the_box_dragged_to_the_bin_is_gone` | `CardCarryTests.A_card_lifted_from_the_box_and_dropped_on_the_bin_is_gone` | #86: repeated a Core rule |
| `PartsBoxTest.A_card_let_go_elsewhere_goes_to_the_box_and_taking_the_card_then_succeeds` | `CardCarryTests.A_card_lifted_from_the_slot_and_dropped_elsewhere_goes_to_the_box_and_not_the_rest_place`; `StockTests.A_card_in_the_parts_box_does_not_stop_the_card_being_taken` | #86: repeated a Core rule |
| `CaptionsCoverageTest.Every_sound_id_the_code_defines_is_in_the_list_the_data_must_cover` | `CaptionsCoverageTests.Every_sound_id_the_code_defines_is_in_the_list_the_data_must_cover` | moved to core (M3): it reads the shipped files, not the engine |
| `CaptionsCoverageTest.Every_sound_id_the_code_defines_has_a_caption_in_the_shipped_data` | `CaptionsCoverageTests.Every_sound_id_the_code_defines_has_a_caption_in_the_shipped_data` | moved to core (M3): it reads the shipped files, not the engine |
| `CaptionsCoverageTest.Every_sound_in_the_shipped_data_is_one_the_code_knows_and_has_a_caption` | `CaptionsCoverageTests.Every_sound_in_the_shipped_data_is_one_the_code_knows_and_has_a_caption` | moved to core (M3): it reads the shipped files, not the engine |
| `CaptionsCoverageTest.The_beep_codes_each_have_a_sound_id_with_a_caption` | `CaptionsCoverageTests.The_beep_codes_each_have_a_sound_id_with_a_caption` | moved to core (M3): it reads the shipped files, not the engine |
| `AssetsTest.The_bench_has_the_parts_boxs_place_and_models_blend_has_the_box` | `AssetsTest.The_bench_has_the_parts_boxs_place`; `tools/tests/models_check_test.sh` (the blend lists every part and prop) | renamed (0019 M4): models.blend is no longer committed, so the test no longer reads it |
| `MachineAssemblyTest.A_card_in_a_drive_bay_is_refused_with_the_part_and_the_bay_named` | `ShopDataTests.Each_invalid_fixture_is_refused_with_an_error_that_names_its_key` | deleted (0027 M3, review rule 9): the fixture `card_in_a_drive_bay` proves the refusal in core |
