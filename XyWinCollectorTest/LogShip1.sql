SELECT	DISTINCT
		PRI.primary_server, 
		PRI.primary_database, PRI.primary_id,
		PRISEC.secondary_server, 
		PRISEC.secondary_database, SEC.secondary_id,
		PRI.last_backup_date, PRIDB.backup_job_id, 
		SEC.last_copied_date, SEC.copy_job_id, 
		MONSEC.last_restored_date, SEC.restore_job_id,  
		PRIDB.monitor_server,
		SEC.*, PRI.*, PRIDB.*, PRISEC.*, MONSEC.*
	FROM [Config].[Monitoring.SqlLogShipping.LogShipCollector-LogShip.Secondary] SEC
		--FULL OUTER JOIN [Config].[Monitoring.SqlLogShipping.LogShipCollector-LogShip.Secondary.Databases] SECDB
		--	ON SEC.secondary_id = SECDB.secondary_id
		FULL OUTER JOIN [Config].[Monitoring.SqlLogShipping.LogShipCollector-LogShip.Monitor.Primary] PRI
			ON SEC.primary_server = PRI.primary_server AND SEC.primary_database = PRI.primary_database
		FULL OUTER JOIN [Config].[Monitoring.SqlLogShipping.LogShipCollector-LogShip.Primary.Databases] PRIDB
			ON PRI.primary_id = PRIDB.primary_id
	    FULL OUTER JOIN [Config].[Monitoring.SqlLogShipping.LogShipCollector-LogShip.Primary.Secondaries] PRISEC
			ON PRI.primary_id = PRISEC.primary_id
		FULL OUTER JOIN [Config].[Monitoring.SqlLogShipping.LogShipCollector-LogShip.Monitor.Secondary] MONSEC
			ON SEC.secondary_id = MONSEC.secondary_id
	ORDER BY PRI.primary_server, PRI.primary_database