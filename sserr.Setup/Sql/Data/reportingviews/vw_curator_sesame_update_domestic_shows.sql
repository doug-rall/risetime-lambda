CREATE OR REPLACE VIEW vw_curator_sesame_update_domestic_shows
AS
SELECT
eps.`id` as `SES_Item_Id`,
'VIDEO' as `SES_Asset_Grp`,
ser.`name` as `SES_Brand`,
'' as `SES_Sub_Brand`,
'' as `SES_Initiative`,
eps.`keywords` as `SES_Keywords`,
eps.`language` as `SES_Language`,
NULL as `SES_Reel_Info`,
ser.`name` as `SES_Series`,
eps.`season` as `SES_Prod_Season`,
eps.`showNumber` as `SES_Show_No`,
eps.`productionType` as `SES_Prod_Dist_Type`,
eps.`title` as `SES_Title`,
'' as `SES_Alt_Title`,
eps.`totalElapsedTime` as `SES_Elaps_Time`,
'' as `SES_Release_Date`,
'' as `SES_Orig_Show_Num`,
'' as `SES_Comments`,
eps.`notes` as `SES_Notes`,
NULL as `SES_Tech_Notes`,
NULL as `SES_Summary`,
eps.`synopsis` as `SES_Synopsis`,
'EPISODE' as `SES_Asset_Comp`,
NULL as `SES_Checksum`,
eps.Modified 
FROM vw_episodes eps
INNER JOIN vw_series ser ON CONVERT( eps.series USING utf8) = ser.DataObjectid
