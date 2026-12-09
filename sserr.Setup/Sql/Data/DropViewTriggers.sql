START TRANSACTION;

DROP PROCEDURE IF EXISTS `refresh_table`;

DROP TABLE IF EXISTS `vfwx_DataObjects`;

DROP TRIGGER IF EXISTS `trg_rpt_DataObjects_au`;

DROP TRIGGER IF EXISTS `trg_rpt_DataObjects_ai`;

DROP TRIGGER IF EXISTS `trg_rpt_Fields_au`;

DROP TRIGGER IF EXISTS `trg_rpt_Fields_ai`;

DROP PROCEDURE IF EXISTS refresh_tables_from_vfwx_DataObjects;

DROP PROCEDURE IF EXISTS refresh_all_reporting_tables;

DROP VIEW IF EXISTS `vw_audio`;

DROP VIEW IF EXISTS `vw_audio_container`;

DROP VIEW IF EXISTS `vw_collections`;

DROP VIEW IF EXISTS `vw_contract`;

DROP VIEW IF EXISTS `vw_curator_sesame_update_domestic_shows`;

DROP VIEW IF EXISTS `vw_curator_sesame_update_video_dom`;

DROP VIEW IF EXISTS `vw_distribution`;

DROP VIEW IF EXISTS `vw_episodes`;

DROP VIEW IF EXISTS `vw_File_1_HBO_Video_Segment_to_Music_Segment_Mapping`;

DROP VIEW IF EXISTS `vw_File_2_HBO_Core_Music_Segment_Data`;

DROP VIEW IF EXISTS `vw_File_3_Music_Participants_Data`;

DROP VIEW IF EXISTS `vw_File_4_HBO_Music_Participant_MASTER_file`;

DROP VIEW IF EXISTS `vw_File_5_HBO_Music_Publishers_And_Splits_Data`;

DROP VIEW IF EXISTS `vw_File_6_HBO_All_Music_Publishers_MASTER`;

DROP VIEW IF EXISTS `vw_goals`;

DROP VIEW IF EXISTS `vw_hier_goals`;

DROP VIEW IF EXISTS `vw_input_data_segment_data`;

DROP VIEW IF EXISTS `vw_musicpublishers`;

DROP VIEW IF EXISTS `vw_participant_container`;

DROP VIEW IF EXISTS `vw_participants`;

DROP VIEW IF EXISTS `vw_PRODUCTION_file`;

DROP VIEW IF EXISTS `vw_roles`;

DROP VIEW IF EXISTS `vw_season`;

DROP VIEW IF EXISTS `vw_segment_container`;

DROP VIEW IF EXISTS `vw_segments`;

DROP VIEW IF EXISTS `vw_SEGMENTS_file`;

DROP VIEW IF EXISTS `vw_series`;

DROP VIEW IF EXISTS `vw_talent`;

COMMIT;
