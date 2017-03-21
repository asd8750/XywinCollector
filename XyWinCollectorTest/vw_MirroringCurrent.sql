USE [FSSqlServerStatus]
GO

/****** Object:  View [Model].[vw_MirroringCurrent]    Script Date: 11/28/2012 8:58:21 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO


/****** Script for SelectTopNRows command from SSMS  ******/
ALTER VIEW [Model].[vw_MirroringCurrent]
AS
WITH Latest AS (
		SELECT		sourceID1, sourceID2, MAX(timeNow) AS timeNow
			FROM	Collect.[SqlMonitoring.MirrorCollector-Mirror.Databases.Performance]
			GROUP BY sourceID1, sourceID2)
    SELECT	PRI.sourceID1 AS PriInstID, PRI.sourceID2 AS PriDBID, 
			MIR.sourceID1 AS MirInstID, MIR.sourceID2 AS MirDBID, PRI.timeNow, 
			SQIPRI.ServerName AS PriServerName, SQIPRI.InstanceName AS PriInstanceName, PRI.DBname AS PriDBname, 
			SQIMIR.ServerName AS MirServerName, SQIMIR.InstanceName AS MirInstanceName, MIR.DBname AS MirDBname, 
			PRI.mirroring_witness_name, PRI.mirroring_guid, PRI.mirroring_state, PRI.mirroring_state_desc, PRI.mirroring_safety_level, 
			PRI.mirroring_failover_lsn, PRI.mirroring_end_of_log_lsn, PRI.mirroring_replication_lsn, ISNULL(PRI.mirroring_redo_queue, 0) AS mirroring_redo_queue,
			MSC.timeStart, MSC.timeEnd, MSC.sampleCnt
		FROM	Collect.[SqlMonitoring.MirrorCollector-Mirror.Databases.Performance] AS PRI 
			INNER JOIN Collect.[SqlMonitoring.MirrorCollector-Mirror.Databases.Performance] AS MIR ON PRI.mirroring_guid = MIR.mirroring_guid 
			INNER JOIN Latest AS Latest_1 ON PRI.sourceID1 = Latest_1.sourceID1 AND PRI.sourceID2 = Latest_1.sourceID2 AND PRI.timeNow = Latest_1.timeNow 
			INNER JOIN Latest AS LATEST2 ON MIR.sourceID1 = LATEST2.sourceID1 AND MIR.sourceID2 = LATEST2.sourceID2 AND MIR.timeNow = LATEST2.timeNow
			INNER JOIN SqlInstances SQIPRI ON (PRI.sourceID1 = SQIPRI.ID)
			LEFT OUTER JOIN SqlInstances SQIMIR ON (MIR.sourceID1 = SQIMIR.ID)
			LEFT OUTER JOIN dbo.fn_MirrorStateChanges(1500) MSC ON PRI.sourceID1 = MSC.sourceID1 AND PRI.sourceID2 = MSC.sourceID2 

     WHERE  (PRI.mirroring_role_desc = 'PRINCIPAL') AND (MIR.mirroring_role_desc = 'MIRROR') 
		AND (MSC.seq = 1)


GO


