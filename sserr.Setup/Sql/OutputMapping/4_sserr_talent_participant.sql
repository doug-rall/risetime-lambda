UPDATE Fields f
INNER JOIN input_data.temp_talent_participants_dataObject_ids ttpdoi ON ttpdoi.TalentDataObjectId = f.DataObjectId
SET f.value = LOWER(CONCAT(
	MID(HEX(ttpdoi.ParticipantDataObjectId), 7,2),
	MID(HEX(ttpdoi.ParticipantDataObjectId), 5,2),
	MID(HEX(ttpdoi.ParticipantDataObjectId), 3,2),
	LEFT(HEX(ttpdoi.ParticipantDataObjectId), 2),'-',
	MID(HEX(ttpdoi.ParticipantDataObjectId), 11,2),
	MID(HEX(ttpdoi.ParticipantDataObjectId), 9,2),'-',
	MID(HEX(ttpdoi.ParticipantDataObjectId), 15,2),
	MID(HEX(ttpdoi.ParticipantDataObjectId), 13,2),'-',
	MID(HEX(ttpdoi.ParticipantDataObjectId), 17,4), '-', 
	RIGHT(HEX(ttpdoi.ParticipantDataObjectId), 12))
)
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'talent' AND FieldTypeName = 'profile');