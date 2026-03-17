/* ========================================================================
 * Copyright (c) 2005-2025 The OPC Foundation, Inc. All rights reserved.
 *
 * OPC Foundation MIT License 1.00
 *
 * Permission is hereby granted, free of charge, to any person
 * obtaining a copy of this software and associated documentation
 * files (the "Software"), to deal in the Software without
 * restriction, including without limitation the rights to use,
 * copy, modify, merge, publish, distribute, sublicense, and/or sell
 * copies of the Software, and to permit persons to whom the
 * Software is furnished to do so, subject to the following
 * conditions:
 *
 * The above copyright notice and this permission notice shall be
 * included in all copies or substantial portions of the Software.
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
 * EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES
 * OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
 * NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
 * HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
 * WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
 * FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR
 * OTHER DEALINGS IN THE SOFTWARE.
 *
 * The complete license agreement can be found here:
 * http://opcfoundation.org/License/MIT/1.00/
 * ======================================================================*/

using Opc.Ua.Security.Certificates;

namespace Opc.Ua
{
    /// <summary>
    /// Stores the configuration settings for a channel.
    /// </summary>
    public class TransportListenerSettings
    {
        /// <summary>
        /// Gets or sets the descriptions for the endpoints supported by the listener.
        /// </summary>
        public EndpointDescriptionCollection Descriptions { get; set; }

        /// <summary>
        /// Gets or sets the configuration for the endpoints.
        /// </summary>
        public EndpointConfiguration Configuration { get; set; }

        /// <summary>
        /// Gets or sets the server certificate type provider.
        /// </summary>
        public CertificateTypesProvider ServerCertificateTypesProvider { get; set; }

        /// <summary>
        /// Gets or Sets the certificate validator.
        /// </summary>
        /// <remarks>
        /// This is the object used by the channel to validate received certificates.
        /// Validatation errors are reported to the application via this object.
        /// </remarks>
        public ICertificateValidator CertificateValidator { get; set; }

        /// <summary>
        /// Gets or sets a reference to the table of namespaces for the server.
        /// </summary>
        /// <remarks>
        /// This is a thread safe object that may be updated by the application at any time.
        /// This table is used to lookup the NamespaceURI for the DataTypeEncodingId when decoding ExtensionObjects.
        /// If the NamespaceURI can be found the decoder will use the Factory to create an instance of a .NET object.
        /// The raw data is passed to application if the NamespaceURI cannot be found or there is no .NET class
        /// associated with the DataTypeEncodingId then.
        /// </remarks>
        /// <seealso cref="Factory" />
        public NamespaceTable NamespaceUris { get; set; }

        /// <summary>
        /// Gets or sets the table of known encodeable objects.
        /// </summary>
        /// <remarks>
        /// This is a thread safe object that may be updated by the application at any time.
        /// This is a table of .NET types indexed by their DataTypeEncodingId.
        /// The decoder uses this table to automatically create the appropriate .NET objects when it
        /// encounters an ExtensionObject in the message being decoded.
        /// The table uses DataTypeEncodingIds with the URI explicitly specified so multiple channels
        /// with different servers can share the same table.
        /// The NamespaceUris table is used to lookup the NamespaceURI from the NamespaceIndex provide
        /// in the encoded message.
        /// </remarks>
        /// <seealso cref="NamespaceUris" />
        public IEncodeableFactory Factory { get; set; }

        /// <summary>
        /// Indicates if the transport listener is used as an endpoint for a reverse connection.
        /// </summary>
        public bool ReverseConnectListener { get; set; }

        /// <summary>
        /// Indicates the max number of channels that can be created by the listener.
        /// 0 indicates no limit.
        /// </summary>
        public int MaxChannelCount { get; set; }

        /// <summary>
        /// Indicates if Http listener requires mutual TLS
        /// Handled only by HttpsTransportListener
        /// In case true, the client should provide it's own valid TLS certificate to the TLS layer for the connection to succeed.
        /// </summary>
        public bool HttpsMutualTls { get; set; }

        /// <summary>
        /// Maximum Client Channels
        /// The listener reserves this number of sockets for connections using this reverse listener. 
        /// This number of channels is shared among all reverse connecting servers.
        /// If the number is exceeded, the new connections from servers will fail, thus also the client cannot establish more connections (e.g. as Sessions) via this reverse listener.
        /// </summary>
        public uint MaxClientChannels { get; set; }

        /// <summary>
        /// Maximum Anonymous Connections
        /// Once a server opens a physical connection (socket) to a client, the connection will be "anonymous" until the server sends the reverse hello.
        /// By sending the reverse hello, the server identifies itself and the connection is no longer Anonymous. 
        /// Identified connections will be added to "waiting connections" from this server until a client session will use it. 
        /// The number of anonymous channels is shared for all incoming connections from all reverse connecting servers to this listener. 
        /// </summary>
        public uint MaxAnonymousConnections { get; set; }

        /// <summary>
        /// Maximum Waiting Connections
        /// The waiting connections are connections which are mapped to the server (the "reverse hello" was sent) but not yet used by a client session.
        /// The used number of waiting connections of one server endpoint does not affect the number of waiting connections of any other server endpoint. 
        /// </summary>
        public uint MaxWaitingConnections { get; set; }

        /// <summary>
        /// Restriction To Single Network Interface
        /// By default the Reverse listener will listen on all network interfaces for incoming connections. 
        /// If listening is restricted to a single IP Address (IPV4 or IPV6) a server can connect only to the IP Address in the URL.
        /// If listening on a specific interface the client URL shall contain an IP Address (not a name) 
        /// </summary>
        public bool RestrictToSingleInterface { get; set; }
        /// <summary>
        /// Single Network interface IP Address
        /// </summary>
        public string SingleNetworkInterfaceIPAddress { get; set; }
    }
}
