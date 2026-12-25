/*
 *    (C) Copyright 1994 Reuters, Oak Brook, Il., All Rights Reserved.
 */
  
#ifndef	__SSL_H__
#define	__SSL_H__

#ifdef VMS
/* The SSL interface for VMS Alpha implementations require that the DEC C default for
 * member alignment on Alpha machines be used. That is to use the natural boundries of
 * the data element. This version of SSL is not supported on VAX machines.
 */
#pragma	member_alignment save
#pragma	member_alignment
#endif

/* Version identifier to be used with sslQueryInterface, sslSnkMount, sslSrcMount, & sslMsgMount */
/* If this list get's updated, T2_map_IdToVersion[] & SSL_IID_VERSIONS in ssl_map.h must be updated as well */
#ifndef SSL_IID_VERSIONS
#define SSL_IID_VERSIONS

#define SSL_IID 1
#define SSL_IID_V45  1

#endif

/* We're using enumerated types for TRUE and FALSE to aid debugging.
 * We have defined the values of the enumeration to be the same as
 * the values typically #define'd for those names.
 */

typedef    enum {
    SSL_FALSE	= 0,
    SSL_TRUE	= 1
} SSL_BOOL;

/* Values for possible returns from SSL 4.0 API function calls */
typedef enum {
	SSL_SUCCESS         = 0,
	SSL_FAILURE         = -1,
	SSL_BAD_ARGUMENT    = -2,
	SSL_NO_RESOURCES    = -3,
	SSL_SYSTEM_ERROR    = -4
} SSL_ERR_CODE;

/* Values for settings of certain properties */
#define	SSL_OFF		0
#define	SSL_ON		1

/* Data Format. The range 0 - 511 is reserved for SSL */
#define	SSL_DF_UNDEFINED		0
#define	SSL_DF_ANSI_PAGE		1
#define	SSL_DF_MARKETFEED_RECORD	2
#define SSL_DF_QFORM			4
#define SSL_DF_TIBMSG			5
#define SSL_DF_MAX_RESERVED	      511

/* Item State Info Codes */
#define	SSL_INFO_NONE               0  /* info code is not provided    */
#define	SSL_INFO_PREEMPTED          1  /* item has been preempted      */
#define	SSL_INFO_NO_RESOURCES       2  /* lack of resources            */
#define	SSL_INFO_NO_PERMISSION      3  /* no permission to access data */
#define	SSL_INFO_NON_UPDATING_ITEM  4  /* item is of non-updating type */
#define	SSL_INFO_FAILOVER_START     5  /* recovery period started      */
#define	SSL_INFO_FAILOVER_COMPLETE  6  /* recovery period completed    */
#define SSL_INFO_TOO_MANY_ITEMS		7  /* requesting too many items	   */
#define SSL_INFO_SRC_UNKNOWN		8  /* source unknown			   */
#define SSL_INFO_NOT_OPEN		    9  /* item not open				   */

/* Value to use to specify all channels, or not applicable */
#define	SSL_ALL_CHANNEL		-1

/* Broadcast Data Types, values 0 - 1023 are reserved for SSL 
 * The predefined values exist for backward compatibility of
 * sink applications with SSL 3.X SSL_DF_ANSI_PAGE type servers.
 */
#define SSL_DT_TIME	          1
#define	SSL_DT_ALERT          2
#define	SSL_DT_HEADLINE       3
#define	SSL_DT_STATUS         4
#define SSL_DT_FULL_IMAGE     5
#define SSL_DT_PARTIAL_IMAGE  6
#define SSL_DT_PASS_THRU	  8
#define	SSL_DT_MAX_RESERVED   1023

/* Value to use to specify no limit to number of messages to process */
#define	SSL_EXHAUST_READ	-1

/* Maximum length of various items */
#define	SSL_MAX_DACS_APPL_ATTRIBUTE  32  /* max DACS application attribute */
#define SSL_MAX_DACS_APPL_NUMBER     511 /* max DACS application Id	  */
#define	SSL_MAX_FILTER_STRING        255 /* TBD */
#define	SSL_MAX_PERMISSION_FIELD     255
#define	SSL_MAX_ITEM_NAME            255

#ifndef SSL_MAX_CRITERIA_NAME
#define	SSL_MAX_CRITERIA_NAME	1000
#endif

#ifndef SSL_MAX_SERVICE_NAME
#define	SSL_MAX_SERVICE_NAME	25
#endif

#ifndef SSL_MAX_SERVER_NAME
#define SSL_MAX_SERVER_NAME          512 /* max SSL Svr name                  */ 
#endif

#ifndef SSL_MAX_SOURCE_NAME
#define	SSL_MAX_SOURCE_NAME	SSL_MAX_SERVICE_NAME
#endif

#define	SSL_MAX_PROTOCOL_NAME	SSL_MAX_SERVICE_NAME
#define SSL_MAX_SOURCE_GROUP_ID           9
#define SSL_MAX_UNCONFIRMED_MESSAGES      10
#define SSL_MAX_UNCONFIRMED_MESSAGES_STRING "10"

/* Minimum Timeout value (seconds) */
#define	SSL_MIN_TIMEOUT		3

/* Minimum Ping Interval value (seconds) */
#define	SSL_MIN_PING_INTERVAL		1

/* Default RRBP Message delimiter */
#define	SSL_MSG_DEFAULT_DELIM	"-"

/* ********************************************* */
/* Mount related options , Used in SessionOptions field 
 *			   of SSL_ET_SESSION_REQ & SSL_ET_SESSION_RESUME_REQ
 */

#define SSL_SO_PERMISSION_DATA  0x0001  /* Used to request the permission data on the mount */ 
#define SSL_SO_SINGLE_OPEN      0x0002  /* Used to request single open on the mount */ 
#define SSL_SO_SRC_LOAD        	0x0004  /* Used to request load information on the mount */ 
#define SSL_SO_RENAME_RECALL    0x0008  /* Used to request that the Source app 
										   send an image after a rename */ 


/* ********************************************* */
/* Mount related types
 */
typedef enum {
	SSL_MV_40	= 1,
	SSL_MV_45
} SSL_MOUNT_VERSION;

typedef enum {
	SSL_MSG_MO_IPC_ROUTE_NAME	= 1,
	SSL_MSG_MO_DELIMITER,
	SSL_MSG_MO_APPLICATION_NAME,
	SSL_MSG_MO_APPLICATION_INSTANCE_ID
} SSL_MSG_MOUNT_OPTION;

typedef enum {
	SSL_SQ_NORMAL           = 1,
	SSL_SQ_RECOVERABLE,
	SSL_SQ_PERSISTENT
} SSL_SESSION_QUALITY;

typedef enum {
	SSL_SNK_MO_IPC_ROUTE_NAME = 1,
	SSL_SNK_MO_WATCHLIST,
	SSL_SNK_MO_SESSION_QUALITY,
	SSL_SNK_MO_SESSION_RESUME,
	SSL_SNK_MO_APPLICATION_NAME,
	SSL_SNK_MO_APPLICATION_INSTANCE_ID,
	SSL_SNK_MO_PERMISSION_DATA,
	SSL_SNK_MO_SINGLE_OPEN,
	SSL_SNK_MO_SRC_LOAD,
	SSL_SNK_MO_RENAME_RECALL,
	SSL_SNK_MO_MOUNT_VERSION,
	SSL_SNK_MO_PORT_NUMBER,
	SSL_SNK_MO_HOST_LIST,
	SSL_SNK_MO_TRACE,
	SSL_SNK_MO_CONNECTION_TIMEOUT,
	SSL_SNK_MO_MAX_REMOUNT_DELAY,
	SSL_SNK_MO_MIN_REMOUNT_DELAY,
	SSL_SNK_MO_NUM_IPC_IN_BUF,
	SSL_SNK_MO_NUM_IPC_OUT_BUF,
	SSL_SNK_MO_PING_INTERVAL,
	SSL_SNK_MO_UNCONFIRMED_MSG,
	SSL_SNK_MO_SNK_RESPONSE_THROTTLE,
	SSL_SNK_MO_BANDWIDTH_ENHANCEMENT,
	/* the following are reserved for internet api */
	SSL_SNK_MO_URL,
	SSL_SNK_MO_COMPRESSION_TYPE,
	SSL_SNK_MO_TUNNEL_CONTROL,
	/* the following is reserved for dacs */
	SSL_SNK_MO_HOST_NAME
} SSL_SINK_MOUNT_OPTION;

typedef enum {
	SSL_SRC_MO_APPLICATION_INSTANCE_ID	= 1,
	SSL_SRC_MO_APPLICATION_NAME,
	SSL_SRC_MO_MAX_MOUNTS,
	SSL_SRC_MO_CONNECTION_TIMEOUT,
	SSL_SRC_MO_NUM_IPC_IN_BUF,
	SSL_SRC_MO_NUM_IPC_OUT_BUF,
	SSL_SRC_MO_PING_INTERVAL,
	SSL_SRC_MO_UNCONFIRMED_MSG,
	SSL_SRC_MO_BANDWIDTH_ENHANCEMENT
} SSL_SOURCE_MOUNT_OPTION;

/* ********************************************* */
/* Open related types
 */
typedef enum {
	SSL_SOO_ATTRIBUTE = 1,
	SSL_SOO_PRIORITY_CLASS,
	SSL_SOO_PRIORITY_COUNT,
	SSL_SOO_REQUEST_TYPE
} SSL_SINK_OPEN_OPTION;

/* ********************************************* */
/* Property related types
 */
typedef enum {
	SSL_OPT_APPLICATION_INSTANCE_ID,    /*  0 */
	SSL_OPT_APPLICATION_NAME,           /*  1 */
	SSL_OPT_BUFFERED_IO,                /*  2 */
	SSL_OPT_CHANNEL_FD,                 /*  3 */
	SSL_OPT_FLUSH,                      /*  4 */
	SSL_OPT_IPC_HOST_NAME,              /*  5 */
	SSL_OPT_IPC_SERVER_NAME,            /*  6 */
	SSL_OPT_LOG_EVENT_FAIL,             /*  7 */
	SSL_OPT_LOG_FUNCTION_ERROR,         /*  8 */
	SSL_OPT_MAX_UNCONFIRMED_MSG_COUNT,  /*  9 */
	SSL_OPT_OPEN_LIMIT,                 /* 10 */
	SSL_OPT_SESSION_KEY,                /* 11 */
	SSL_OPT_SESSION_OPTIONS,            /* 12 */
	SSL_OPT_SESSION_TIMEOUT,            /* 13 */
	SSL_OPT_UNCONFIRMED_MSG_COUNT,      /* 14 */
	SSL_SNK_IMAGE_ONLY,                 /* 15 */
	SSL_SNK_MAX_RETRY_DELAY,            /* 16 */
	SSL_SNK_MIN_RETRY_DELAY,            /* 17 */
	SSL_SNK_PRIORITY_CLASS,             /* 18 */
	SSL_SNK_PRIORITY_COUNT,             /* 19 */
	SSL_SNK_RESPONSE_THROTTLE,          /* 20 */
	SSL_SRC_MAX_SESSIONS,               /* 21 */
	SSL_SRC_SET_LOAD,                   /* 22 */
	SSL_SESSION_SNK_VERSION,            /* 23 */
	SSL_MSG_DELIM_CHAR,                 /* 24 */
	SSL_MSG_BUFFER_PERCENTAGE,          /* 25 */
	SSL_MSG_BUFFER_HIGH_WATER,          /* 26 */
	SSL_MSG_BUFFER_LOW_WATER            /* 27 */
} SSL_OPTION_CODE;

/* ********************************************* */
/* Item related types
 */
typedef enum ssl_Item_State {
	SSL_IS_OK,
	SSL_IS_STALE,
	SSL_IS_CLOSED,
	SSL_IS_CLOSED_RECOVER,
	SSL_IS_NO_CHANGE
} SSL_ITEM_STATE;


/*  1 -  20  SSL-Defined Insert Status Codes
 * 21 - 255  Source Service Definied Insert Status Codes
 */
typedef enum ssl_Insert_Nak_Code {
	SSL_INS_ACCESS_DENIED      = 1,
	SSL_INS_DENIED_BY_SRC      = 2,
	SSL_INS_SRC_DOWN           = 3,
	SSL_INS_SRC_UNKNOWN        = 4,
	SSL_INS_NO_RESOURCES       = 5,
	SSL_INS_NO_RESP            = 6,
	SSL_INS_GATEWAY_DOWN       = 7
} SSL_INSERT_NAK_CODE;
 

typedef enum ssl_Request_Type {
	SSL_RT_SNAPSHOT	= 0,
	SSL_RT_NORMAL	= 2,
	SSL_RT_HOST	= 3
} SSL_REQUEST_TYPE;

/* ********************************************* */
/* Event related types
 */

typedef enum ssl_Event_Retcode {
	SSL_ER_EVENT_HANDLE_FAIL,
	SSL_ER_EVENT_HANDLE_LOG,
	SSL_ER_EVENT_HANDLE_OK,
	SSL_ER_EVENT_HANDLE_PUNT
} SSL_EVENT_RETCODE;

typedef enum Source_Server_Status {
	SSL_SS_SERVER_DOWN,
	SSL_SS_SERVER_UP
} SSL_SERVICE_STATUS;


typedef enum ssl_Session_Status {
	SSL_SS_DELETED=1,
	SSL_SS_SUSPENDED
} SSL_SESSION_STATUS;


typedef enum ssl_Event_Type {
	/* SSL_EC_DATA */
	SSL_ET_ITEM_IMAGE,                  /*  0 */
	SSL_ET_ITEM_UPDATE,                 /*  1 */
	SSL_ET_UNSOLICITED_IMAGE,           /*  2 */

	/* SSL_EC_GROUP_STATUS */
	SSL_ET_GROUP_STATUS_CLOSED,         /*  3 */
	SSL_ET_GROUP_STATUS_CLOSED_RECOVER, /*  4 */
	SSL_ET_GROUP_STATUS_INFO,           /*  5 */
	SSL_ET_GROUP_STATUS_OK,             /*  6 */
	SSL_ET_GROUP_STATUS_STALE,          /*  7 */

	/* SSL_EC_ITEM_STATUS */
	SSL_ET_ITEM_STATUS_CLOSED,          /*  8 */
	SSL_ET_ITEM_STATUS_CLOSED_RECOVER,  /*  9 */
	SSL_ET_ITEM_STATUS_INFO,            /* 10 */
	SSL_ET_ITEM_STATUS_OK,              /* 11 */
	SSL_ET_ITEM_STATUS_STALE,           /* 12 */

	/* SSL_EC_INSERT_RESPONSE */
	SSL_ET_INSERT_ACK,                  /* 13 */
	SSL_ET_INSERT_NAK,                  /* 14 */

	/* SSL_EC_MESSAGE_STATUS */
	SSL_ET_MESSAGE_STATUS_CLOSED,       /* 15 */
	SSL_ET_MESSAGE_STATUS_INFO,         /* 16 */

	/* SSL_EC_SESSION_CTL */
	SSL_ET_SESSION_ACCEPTED,            /* 17 */
	SSL_ET_SESSION_DISCONNECTED,        /* 18 */
	SSL_ET_SESSION_DISMOUNT,            /* 19 */
	SSL_ET_SESSION_RECONNECTED,         /* 20 */
	SSL_ET_SESSION_REJECTED,            /* 21 */
	SSL_ET_SESSION_REQ,                 /* 22 */
	SSL_ET_SESSION_RESUME_REQ,          /* 23 */

	/* NO class definition associated with the following events*/
	SSL_ET_ACCESS_LOCK,                 /* 24 */
	SSL_ET_BROADCAST,                   /* 25 */
	SSL_ET_CLOSE_REQ,                   /* 26 */
	SSL_ET_CRITERIA_ACK,                /* 27 */
	SSL_ET_CRITERIA_ADD_ITEMS,          /* 28 */
	SSL_ET_CRITERIA_CLOSE,              /* 29 */
	SSL_ET_CRITERIA_DELETE_ITEMS,       /* 30 */
	SSL_ET_CRITERIA_OPEN,               /* 31 */
	SSL_ET_CRITERIA_NAK,                /* 32 */
	SSL_ET_GROUP_ID,                    /* 33 */
	SSL_ET_GROUP_MERGE,                 /* 34 */
	SSL_ET_IMAGE_REQ,                   /* 35 */
	SSL_ET_INSERT,                      /* 36 */
	SSL_ET_MESSAGE,                     /* 37 */
	SSL_ET_PARTIAL_IMAGE_REQ,           /* 38 */
	SSL_ET_PERMISSION_DATA,             /* 39 */
	SSL_ET_PRIORITY,                    /* 40 */
	SSL_ET_PROPERTY_CHANGE,             /* 41 */
	SSL_ET_RENAME,                      /* 42 */
	SSL_ET_SRC_IMAGE_REQ_THROTTLE,      /* 43 */
	SSL_ET_SRC_LOAD,                    /* 44 */
	SSL_ET_SERVICE_INFO,                /* 45 */
	SSL_ET_SRC_SERVER_MODE,             /* 46 */
	SSL_ET_UNCONFIRMED_MSG_COUNT,       /* 47 */
	SSL_ET_CLOSE_BY_TAG_REQ,            /* 48 */
	SSL_ET_CRITERIA_INFO                /* 49 */
} SSL_EVENT_TYPE;

typedef enum ssl_Event_Class_Type {
	SSL_EC_DEFAULT_HANDLER,
	SSL_EC_DATA,
	SSL_EC_INSERT_RESPONSE,
	SSL_EC_ITEM_STATUS,
	SSL_EC_MESSAGE_STATUS,
	SSL_EC_SESSION_CTL,
	SSL_EC_GROUP_STATUS
} SSL_EVENT_CLASS_TYPE;

/* ********************************************* */
/* Structure Definitions
 */

typedef struct ssl_Access_Control {
        char            *ServiceName;
        char            Operator;       /* `&' or `|' */
        unsigned short  NumberOfECs;
        unsigned long   *EntitlementCodes; /* Pointer to an array of entitlement codes */
} SSL_ACCESS_CONTROL_TYPE;

typedef struct ssl_Item_Type {
	unsigned short	DataFormat;
	unsigned short	DataDescriptor;
} SSL_ITEM_TYPE;

/* Criteria Name Types */
typedef enum {
	SSL_CNT_PRESET=0  /* CriteriaName is a menber of a predefined set of character strings */
} SSL_CRITERIA_NAME_TYPE;

typedef struct ssl_Criteria_InfoBlock {
        short   Code;
        long    Value;   /* 4 bytes */
        char    *Text;   /* length limit 80 bytes */
} SSL_CRITERIA_INFO_BLOCK_TYPE;

/* Bit Flags for OperatingMode */
#ifndef SSL_OPERATING_MODE_OPTIONS

#define SSL_OPERATING_MODE_OPTIONS
#define SSL_OM_STANDBY				0x0001
#define SSL_OM_ACTIVE				0x0002
#define SSL_OM_ACTIVE_NO_STANDBY	0x0003

#endif

/* Bit Flags for Criteria Open Options */
#ifndef SSL_CRITERIA_OPEN_OPTIONS

#define SSL_CRITERIA_OPEN_OPTIONS
#define SSL_COO_DATA                   0x0001
#define SSL_COO_PERMISSIONED_NAMES     0x0002
#define SSL_COO_NONPERMISSIONED_NAMES  0x0004
#define SSL_COO_UNIQUE_DATA_STREAM     0x0008
#define SSL_COO_SNAPSHOT_ONLY          0x0010

#endif

/* Bit Flags for Criteria Items Lists*/
#ifndef SSL_CRITERIA_ITEMS_LISTS_FLAGS

#define SSL_CRITERIA_ITEMS_LISTS_FLAGS
#define SSL_CAI_ITEM_WATCHED            0x0001
#define SSL_CAI_ITEM_NOT_PERMISSIONED   0x0002

#endif

/* Protocol Version (PV) definitions
*
* Note: A new Protocol Version must be assigned a higher value than
*       all earlier Protocol Versions.
*       When a Protocol Version definition is added/deleted/modified, the
*       following conversion table must be modified:
*       1) T2_IPC_PV_CONV_TBL[] (ipc_msgs.h)
*       2) SSL_IPC_PROTOCOL_VERSIONS (cssl.h) 
*/
 
#ifndef SSL_IPC_PROTOCOL_VERSIONS 
#define SSL_IPC_PROTOCOL_VERSIONS 
#define IPC_PV_SSL_3_0              1  /* SSL Release 3.0.0 */
#define IPC_PV_SSL_3_0_1            2  /* SSL Release 3.0.1 */
#define IPC_PV_SSL_32               3  /* SSL Release 3.2   */
#define IPC_PV_SSL_4                4  /* SSL Release 4.0   */
#define IPC_PV_SSL_45               5  /* SSL Release 4.5   */
#endif 



typedef struct ssl_Access_Lock {
	char           *ServiceName;	/* Ignored on Source */
	char           *ItemName;
	int            DataLength;
	char           *Data;
	void           *ClientItemTag;
} SSL_ACCESS_LOCK_TYPE;

typedef struct ssl_Broadcast {
	char           *ServiceName;	/* Ignored on Source */
	SSL_ITEM_TYPE  BroadcastType;
	int            DataLength;
	char           *Data;
} SSL_BROADCAST_TYPE;

typedef struct ssl_Close_Req {
	char           *ServiceName;
	char           *ItemName;
} SSL_CLOSE_REQ_TYPE;

typedef struct ssl_Close_By_Tag_Req {
	char           *ServiceName;
	char           *ItemName;
	long           ClientItemTag;
} SSL_CLOSE_BY_TAG_REQ_TYPE;

typedef struct ssl_Criteria_Ack {
	char           *ServiceName;
	char           *CriteriaName;
	long           CriteriaId;
	long           RequestTag;
} SSL_CRITERIA_ACK_TYPE;

typedef struct ssl_Criteria_Add_Items {
   char            *ServiceName;
   long            CriteriaId;
   short           DataInfo;
   int             NumberOfItems;
   char            **NamesList;
} SSL_CRITERIA_ADD_ITEMS_TYPE;

typedef struct ssl_Criteria_Close {
	char          *ServiceName;
	long          CriteriaId;
} SSL_CRITERIA_CLOSE_TYPE;

typedef struct ssl_Criteria_Delete_Items {
   char           *ServiceName;
   long           CriteriaId;
   int            NumberOfItems;
   char           **NamesList;
} SSL_CRITERIA_DELETE_ITEMS_TYPE;

typedef struct ssl_Criteria_Info {
   char                          *ServiceName;
   long                          CriteriaId;
   short                         NumberOfInfoBlocks;  /* Number of Info Block Elements */
   SSL_CRITERIA_INFO_BLOCK_TYPE  *InfoList;           /* Pointer to array of InfoBlocks */
} SSL_CRITERIA_INFO_TYPE;

typedef struct ssl_Criteria_Nak {
	char          *ServiceName;
	char          *CriteriaName;
	long          RequestTag;
	int           InfoCode;
	char          *Text;
} SSL_CRITERIA_NAK_TYPE;

typedef struct ssl_Criteria_Open {
	char                      *ServiceName;
	char                      *CriteriaName;
	long                      RequestTag;
	SSL_CRITERIA_NAME_TYPE    NameType;
	short                     OpenOptions;
} SSL_CRITERIA_OPEN_TYPE;

typedef struct ssl_Group_Id {
	char               *ServiceName;	/* Ignored on Source */
	char               *ItemName;
	unsigned long      GroupId;	
	long               ClientItemTag;
} SSL_GROUP_ID_TYPE;

typedef struct ssl_Group_Merge {
	char               *ServiceName;	/* Ignored on Source */
	unsigned long      GroupId;	
	unsigned long      IntoGroupId;	
} SSL_GROUP_MERGE_TYPE;

typedef struct ssl_Group_Status {
	char               *ServiceName;	/* Ignored on Source */
	unsigned long      GroupId;
	int                StateInfoCode;
	char               *Text;
} SSL_GROUP_STATUS_TYPE;

typedef struct ssl_Image_Req {
	char               *ServiceName;
	char               *ItemName;
	SSL_REQUEST_TYPE   RequestType;
	unsigned short     PriorityClass;	/* 0 <= class <= 10 */
	unsigned short     PriorityCount;	/* 0 < count */
	long               ClientItemTag;   /* Renamed from SslReqTag */
	char               *Attribute;      /* See SSL_SOO_ATTRIBUTE in 
                                           SSL_ET_IMAGE_REQ NULL if omitted */
} SSL_IMAGE_REQ_TYPE;

typedef struct ssl_Insert {
	char       *ServiceName;
	char       *InsertName;
	long       InsertTag;
	int        DataLength;
	char       *Data;
} SSL_INSERT_TYPE;

typedef struct ssl_Insert_Response {
	char                  *ServiceName;	/* Ignored on Source */
	char                  *InsertName;
	long                  InsertTag;
	int                   DataLength;
	char                  *Data;
	SSL_INSERT_NAK_CODE   InsertNakCode;
} SSL_INSERT_RESPONSE_TYPE;

typedef struct ssl_Item_Image {
	char                  *ServiceName;     /* Ignored on Source */
	char                  *ItemName;
	SSL_ITEM_TYPE         ItemType;
	int                   DataLength;
	char                  *Data;
	unsigned short        SequenceNum;      /* Ignored on Sink */
	long                  ClientItemTag;    /* Ignored on Source */
	char                  *PreviousName;
	char                  *NextName;
	unsigned long         GroupId;          
	SSL_ITEM_STATE        ItemState;        /* Usually Ignored on Sink */
	int                   StateInfoCode;    /* Usually Ignored on Sink */
	char                  *Text;            /* Usually Ignored on Sink */
} SSL_ITEM_IMAGE_TYPE;

typedef struct ssl_Item_Status {
	char                  *ServiceName;     /* Ignored on Source */
	char                  *ItemName;
	int                   StateInfoCode;
	char                  *Text;
	long                  ClientItemTag;    /* Ignored on Source */
} SSL_ITEM_STATUS_TYPE;

typedef struct ssl_Item_Update {
	char                  *ServiceName;     /* Ignored on Source */
	char                  *ItemName;
	SSL_ITEM_TYPE         ItemType;
	int                   DataLength;
	char                  *Data;
	unsigned short        SequenceNum;      /* Ignored on Sink */
	long                  ClientItemTag;    /* Ignored on Source */
} SSL_ITEM_UPDATE_TYPE;

typedef struct ssl_Message {
	char       *ProtocolName;
	char       *FilterString;
	int        DataLength;
	char       *Data;
	void       *ClientItemTag;
} SSL_MESSAGE_TYPE;

typedef struct ssl_Message_Status {
	char       *ProtocolName;
	char       *FilterString;
	int        StateInfoCode;
	int        DataLength;
	char       *Data;
	char       *Text;
	void       *ClientItemTag;
} SSL_MESSAGE_STATUS_TYPE;

typedef struct ssl_Partial_Image_Req {
	char               *ServiceName;
	char               *ItemName;
	SSL_REQUEST_TYPE   RequestType;
	unsigned short     PriorityClass;   /* 0 <= class <= 10 */
	unsigned short     PriorityCount;   /* 0 < count */
	long               ClientItemTag;   /* Replaces SslReqTag */
	char               *Attribute;      /* See SSL_SOO_ATTRIBUTE in
                                           sslsnkOpen(). NULL if omitted. */
	int                NumberOfFids;    /* > 0 if a partial request. 
                                           = 0 if a full request */
	short              *FidsList;       /* Pointer to an integer array of FIDs,
                                           FidsList[NumberOfFids]. Meaningful
                                           only if NumberOfids > 0 */
} SSL_PARTIAL_IMAGE_REQ_TYPE;

typedef struct ssl_Permission_Data {
	char                     *ServiceName;
	char                     *ItemName;
	long                     ClientItemTag;
	int                      NumberOfACs;
	SSL_ACCESS_CONTROL_TYPE  *AccessControls;
} SSL_PERMISSION_DATA_TYPE;

typedef struct ssl_Priority {
	char              *ServiceName;
	char              *ItemName;
	unsigned short    PriorityClass;	/* 0 <= class <= 10 */
	unsigned short    PriorityCount;	/* 0 < count */
} SSL_PRIORITY_TYPE;

typedef struct ssl_Property_Change {
	SSL_OPTION_CODE   OptionCode;
} SSL_PROPERTY_CHANGE_TYPE;

typedef struct ssl_Rename {
	char              *ServiceName;     /* Ignored on Source */
	char              *ItemName;
	char              *NewName;
	long              ClientItemTag;    /* Ignored on Source */
	SSL_BOOL          ItemInCache;      /* Ignored on Sink */
} SSL_RENAME_TYPE;

typedef struct ssl_Service_Info {
	char                  *ServiceName;
	SSL_SERVICE_STATUS    ServiceStatus;
	unsigned short        DataFormat;
	unsigned long         OpenLimit;
} SSL_SERVICE_INFO_TYPE;

typedef struct ssl_Session_Disconnected {
	char      *Text;
} SSL_SESSION_DISCONNECTED_TYPE;

typedef struct ssl_Session_Reconnected {
	char            *IPCHostName;
	unsigned long   NumberOfLostMessages;
} SSL_SESSION_RECONNECTED_TYPE;

typedef struct ssl_Session_Req{
	char                   *UserName;
	int                    SessionChannel;
	SSL_SESSION_QUALITY    SessionQuality;
	unsigned long          SessionKey;
	unsigned long          SessionOptions;
} SSL_SESSION_REQ_TYPE;

typedef struct ssl_Session_Accepted{
	unsigned long          OpenLimit;
	SSL_SESSION_QUALITY    SessionQuality;
	unsigned long          SessionOptions;
} SSL_SESSION_ACCEPTED_TYPE;

typedef struct ssl_Session_Dismount {
	SSL_SESSION_STATUS     SessionStatus;
	char                   *Text;
} SSL_SESSION_DISMOUNT_TYPE;

typedef struct ssl_Session_Rejected{
	int        InfoCode;
	char       *Text;
} SSL_SESSION_REJECTED_TYPE;

typedef struct ssl_Src_Image_Req_Throttle{
	char                *ServiceName;
	unsigned long       ThrottleLimit;
} SSL_SRC_IMAGE_REQ_THROTTLE_TYPE;

typedef struct ssl_Src_Load{
	char         *ServiceName;
	long         LoadFactor;
}SSL_SRC_LOAD_TYPE;

typedef struct ssl_Src_Server_Mode {
	char		      *ServiceName;
	unsigned long     OperatingMode;
} SSL_SRC_SERVER_MODE_TYPE;

typedef struct ssl_Unconfirmed_Msg_Count {
	unsigned long     UnconfirmedMsgCount;
} SSL_UNCONFIRMED_MSG_COUNT_TYPE;

typedef union {
	SSL_ACCESS_LOCK_TYPE              AccessLock;
	SSL_BROADCAST_TYPE                Broadcast;
	SSL_CLOSE_REQ_TYPE                CloseReq;
	SSL_GROUP_ID_TYPE                 GroupId;
	SSL_GROUP_MERGE_TYPE              GroupMerge;
	SSL_GROUP_STATUS_TYPE             GroupStatus;
	SSL_IMAGE_REQ_TYPE                ImageReq;
	SSL_INSERT_TYPE                	  Insert;
	SSL_INSERT_RESPONSE_TYPE          InsertResponse;
	SSL_ITEM_IMAGE_TYPE               ItemImage;
	SSL_ITEM_STATUS_TYPE              ItemStatus;
	SSL_ITEM_UPDATE_TYPE              ItemUpdate;
	SSL_MESSAGE_TYPE                  Message;
	SSL_MESSAGE_STATUS_TYPE           MessageStatus;
	SSL_PRIORITY_TYPE                 Priority;
	SSL_PROPERTY_CHANGE_TYPE          PropertyChange;
	SSL_RENAME_TYPE                   Rename;
	SSL_SERVICE_INFO_TYPE             ServiceInfo;
	SSL_SESSION_DISCONNECTED_TYPE     SessionDisconnected;
	SSL_SESSION_RECONNECTED_TYPE      SessionReconnected;

	/* New in SSL 4.5 */
	SSL_CRITERIA_ACK_TYPE             CriteriaAck;
	SSL_CRITERIA_ADD_ITEMS_TYPE       CriteriaAddItems;
	SSL_CRITERIA_CLOSE_TYPE	          CriteriaClose;
	SSL_CRITERIA_DELETE_ITEMS_TYPE    CriteriaDeleteItems;
	SSL_CRITERIA_OPEN_TYPE            CriteriaOpen;
	SSL_CRITERIA_NAK_TYPE             CriteriaNak;
	SSL_ITEM_IMAGE_TYPE               UnsolicitedImage;
	SSL_PARTIAL_IMAGE_REQ_TYPE        PartialImageReq;
	SSL_PERMISSION_DATA_TYPE          PermissionData;
	SSL_SESSION_ACCEPTED_TYPE         SessionAccepted;
	SSL_SESSION_DISMOUNT_TYPE         SessionDismount;
	SSL_SESSION_REJECTED_TYPE         SessionRejected;
	SSL_SESSION_REQ_TYPE              SessionReq;
	SSL_SESSION_REQ_TYPE              SessionResumeReq;
	SSL_SRC_IMAGE_REQ_THROTTLE_TYPE   SrcImageReqThrottle;
	SSL_SRC_LOAD_TYPE                 SrcLoad;
	SSL_SRC_SERVER_MODE_TYPE          SrcServerMode;
	SSL_UNCONFIRMED_MSG_COUNT_TYPE    UnconfirmedMsgCount;
	SSL_CLOSE_BY_TAG_REQ_TYPE         CloseByTagReq;
	SSL_CRITERIA_INFO_TYPE            CriteriaInfo;
} SSL_EVENT_INFO;

/**************************************************************
* This portion defines the interface struct SSL_INTERFACE_TYPE 
 * that contains pointers to the SSL functions
 */

typedef struct{
	int  (*sslDispatchEvent) (int Channel, int MaxEvents);
	int (*sslErrorLog)(char *LogFileName, int LogFileSize);
	char *( *sslGetErrorText) (int Channel);
	int ( *sslGetProperty) (int Channel, SSL_OPTION_CODE OptionCode,
								void *OptionValue);
	int ( *sslDeregisterCallBack) (int Channel, SSL_EVENT_TYPE EventCode);
	int ( *sslDeregisterClassCallBack) (int Channel, SSL_EVENT_CLASS_TYPE EventCode);
	int ( *sslMsgClose) (int Channel, char *ProtocolName, char *FilterString);
	int ( *sslMsgMount) (char *UserName, ...);
	int ( *sslMsgOpen) (int Channel, char *ProtocolName,
	char *FilterString, void *ClientItemTag, ...);
	int ( *sslPostEvent) (int Channel, SSL_EVENT_TYPE EventType,
							SSL_EVENT_INFO *EventInfo);
	int ( *sslRegisterCallBack) (int Channel, SSL_EVENT_TYPE EventCode,
								SSL_EVENT_RETCODE (*Event_Function)(int, SSL_EVENT_TYPE,
								SSL_EVENT_INFO *, void *), void *ClientEventTag);
	int ( *sslRegisterClassCallBack) (int Channel,
								SSL_EVENT_CLASS_TYPE EventCode,
								SSL_EVENT_RETCODE (*Event_Function)(int, SSL_EVENT_TYPE,
								SSL_EVENT_INFO *, void *), void *ClientEventTag);
	int ( *sslSetProperty) (int Channel, SSL_OPTION_CODE OptionCode,
								void *OptionValue);
	int ( *sslSnkMount) (char *UserName, ...);
	int ( *sslSrcMount) (char *UserName, char *IPCServerName, ...);

}SSL_INTERFACE_TYPE_V45, SSL_INTERFACE_TYPE;

/* ********************************************************************* */
/* SSL 4.5 Public Function Prototypes */

#ifndef HAVE_PROTOTYPES
# if defined(__cplusplus) || defined(__STDC__) || defined(_WIN16) || \
		defined(_WIN32)
#  define HAVE_PROTOTYPES
# endif
#endif

#ifdef HAVE_PROTOTYPES
# define        SSL_ARGS(args)      args    /* prototype declaration */
#else
# define        SSL_ARGS(args)      ()      /* K&R declaration */
#endif

#if !defined(DLL_IMPORT)
#if defined(_WIN32)
#define DLL_IMPORT      __declspec( dllimport )
#else
#define DLL_IMPORT
#endif
#endif

#if defined(__cplusplus)
extern "C" {
#endif


extern int  sslQueryInterface SSL_ARGS((int IID_VALUE, void *InterfaceStructure, int InterfaceSize));

#if defined(__cplusplus)
} // extern "C"
#endif

#ifdef VMS
#pragma member_alignment restore
#endif

#endif	/* __SSL_H__ */
