INSERT INTO Collections
( `silo`, `id`, `status` )
SELECT 
UNHEX('DFCB1778E31DB547A952C189B4A3A071') as `silo`,
tsdoi.CollectionId as `id`,
1 as `status`
FROM input_data.temp_seasons_dataObject_ids tsdoi
GROUP BY tsdoi.CollectionId;

UPDATE DataObjects d
INNER JOIN input_data.temp_seasons_dataObject_ids tsdoi ON d.id = tsdoi.SeasonDataObjectId
SET d.collectionid = tsdoi.CollectionId;

UPDATE Fields f
INNER JOIN input_data.temp_seasons_dataObject_ids tsdoi ON tsdoi.SeriesDataObjectId = f.DataObjectId
SET f.value = CONCAT('7817cbdf-1de3-47b5-a952-c189b4a3a071_', LOWER(CONCAT(
	MID(HEX(tsdoi.collectionid), 7,2),
	MID(HEX(tsdoi.collectionid), 5,2),
	MID(HEX(tsdoi.collectionid), 3,2),
	LEFT(HEX(tsdoi.collectionid), 2),'-',
	MID(HEX(tsdoi.collectionid), 11,2),
	MID(HEX(tsdoi.collectionid), 9,2),'-',
	MID(HEX(tsdoi.collectionid), 15,2),
	MID(HEX(tsdoi.collectionid), 13,2),'-',
	MID(HEX(tsdoi.collectionid), 17,4), '-', 
	RIGHT(HEX(tsdoi.collectionid), 12))
))
WHERE FieldTypeid = (SELECT FieldTypeid FROM temp_fieldtype_ids WHERE DataObjectName = 'series' AND FieldTypeName = 'seasons');