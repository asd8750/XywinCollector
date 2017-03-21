DECLARE @LatestSample Datetime;
SELECT @LatestSample=MAX(timeNow) 
		FROM [Collect].[SqlMonitoring.MirrorCollector-Mirror.Ports.Performance];

SELECT PSRC.*, PDST.*,
	PSRC.sourceID1, PSRC.sourceID2, pSRC.timeNow, PSRC.local_net_address, PSRC.local_tcp_port, PSRC.client_net_address, PSRC.client_tcp_port, 
	PSRC.login_state_desc, PSRC.login_state_desc,  PSRC.connect_time, PSRC.last_read, PSRC.last_write, PDST.state_desc
	FROM [Collect].[SqlMonitoring.MirrorCollector-Mirror.Ports.Performance] PSRC
		FULL OUTER JOIN [Collect].[SqlMonitoring.MirrorCollector-Mirror.Ports.Performance] PDST
			ON (PSRC.local_net_address = PDST.client_net_address) 
			  AND (PDST.local_net_address = PSRC.client_net_address) 
			  AND ((PSRC.local_tcp_port = PDST.client_tcp_port) OR (PDST.local_tcp_port = PSRC.client_tcp_port))
	WHERE PSRC.endpoint_id = 0 AND PSRC.local_net_address <> '::1' 
		AND PSRC.timeNow = @LatestSample
		AND PDST.timeNow = @LatestSample
		AND PSRC.timeNow = PDST.timeNow
	ORDER BY PSRC.local_net_address, PSRC.client_net_address