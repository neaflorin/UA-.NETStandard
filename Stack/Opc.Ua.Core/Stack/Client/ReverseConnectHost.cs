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

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Opc.Ua.Bindings;

namespace Opc.Ua
{
    /// <summary>
    /// Reverse Connect Client Host.
    /// </summary>
    public class ReverseConnectHost
    {
        /// <summary>
        /// Create reverse connect host
        /// </summary>
        /// <param name="telemetry">Telemetry context to use</param>
        public ReverseConnectHost(ITelemetryContext telemetry)
        {
            m_telemetry = telemetry;
            m_logger = telemetry.CreateLogger<ReverseConnectHost>();
        }

        /// <summary>
        /// Creates a new reverse listener host for a client.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="url"/> is <c>null</c>.</exception>
        /// <exception cref="ServiceResultException"></exception>
        public void CreateListener(
            Uri url,
            ConnectionWaitingHandlerAsync onConnectionWaiting,
            EventHandler<ConnectionStatusEventArgs> onConnectionStatusChanged)
        {
            if (url == null)
            {
                throw new ArgumentNullException(nameof(url));
            }

            ITransportListener listener = TransportBindings.Listeners.Create(
                url.Scheme,
                m_telemetry);

            m_listener =
                listener
                ?? throw ServiceResultException.Create(
                    StatusCodes.BadProtocolVersionUnsupported,
                    "Unsupported transport profile for scheme {0}.",
                    url.Scheme);
            Url = url;
            m_onConnectionWaiting = onConnectionWaiting;
            m_onConnectionStatusChanged = onConnectionStatusChanged;
        }

        /// <summary>
        /// Creates a new reverse listener host for a client with parameters
        /// </summary>
        /// <param name="url"></param>
        /// <param name="OnConnectionWaiting"></param>
        /// <param name="OnConnectionStatusChanged"></param>
        /// <param name="maxClientChannels"></param>
        /// <param name="maxAnonymousConnections"></param>
        /// <param name="maxWaitingConnections"></param>
        /// <param name="restrictToSingleInterface"></param>
        /// <param name="singleNetworkInterfaceIPAddress"></param>
        public void CreateListener(
            Uri url,
            ConnectionWaitingHandlerAsync OnConnectionWaiting,
            EventHandler<ConnectionStatusEventArgs> OnConnectionStatusChanged,
            uint maxClientChannels,
            uint maxAnonymousConnections,
            uint maxWaitingConnections,
            bool restrictToSingleInterface,
            string singleNetworkInterfaceIPAddress
            )
        {
            m_maxClientChannels = maxClientChannels;
            m_maxAnonymousConnections = maxAnonymousConnections;
            m_maxWaitingConnections = maxWaitingConnections;
            m_restrictToSingleInterface = restrictToSingleInterface;
            m_singleNetworkInterfaceIPAddress = singleNetworkInterfaceIPAddress;

            CreateListener(url, OnConnectionWaiting, OnConnectionStatusChanged);
        }

        /// <summary>
        /// The Url which is used by the transport listener.
        /// </summary>
        public Uri Url { get; private set; }

        /// <summary>
        /// Opens a reverse listener host.
        /// </summary>
        public void Open()
        {
            // create the UA listener.
            try
            {
                var settings = new TransportListenerSettings
                {
                    Descriptions = null,
                    Configuration = null,
                    CertificateValidator = null,
                    NamespaceUris = null,
                    Factory = null,
                    ReverseConnectListener = true,
                    MaxChannelCount = 0,
                    MaxClientChannels = m_maxClientChannels,
                    MaxAnonymousConnections = m_maxAnonymousConnections,
                    MaxWaitingConnections = m_maxWaitingConnections,
                    RestrictToSingleInterface = m_restrictToSingleInterface,
                    SingleNetworkInterfaceIPAddress = m_singleNetworkInterfaceIPAddress
                };

                m_logger.LogInformation("Open reverse connect listener for {Url}.", Url);

                m_listener.Open(Url, settings, null);

                m_listener.ConnectionWaiting += m_onConnectionWaiting;
                m_listener.ConnectionStatusChanged += m_onConnectionStatusChanged;
            }
            catch (Exception e)
            {
                m_logger.LogError(e, "Could not open listener for {Url}.", Url);
                throw;
            }
        }

        /// <summary>
        /// Close the reverse connect listener.
        /// </summary>
        public void Close()
        {
            m_listener.ConnectionWaiting -= m_onConnectionWaiting;
            m_listener.ConnectionStatusChanged -= m_onConnectionStatusChanged;
            m_listener.Close();
        }

        /// <summary>
        /// Get waiting connections
        /// </summary>
        /// <returns></returns>
        public List<TcpConnectionWaitingEventArgs> GetWaitingConnections()
        {
            List<TcpConnectionWaitingEventArgs> waitingConnections = new List<TcpConnectionWaitingEventArgs>();


            if (m_listener != null)
            {
                if (m_listener is TcpTransportListener)
                {
                    TcpTransportListener tcpTransportListener = m_listener as TcpTransportListener;
                    if (tcpTransportListener != null)
                    {
                        foreach (Uri uri in tcpTransportListener.WaitingConnections.Keys)
                        {
                            ConcurrentStack<TcpConnectionWaitingEventArgs> tcpConnectionWaitings = tcpTransportListener.WaitingConnections[uri];
                            if (tcpConnectionWaitings != null)
                            {
                                foreach (TcpConnectionWaitingEventArgs waitingConnection in tcpConnectionWaitings)
                                {
                                    TcpMessageSocket tcpMessageSocket = waitingConnection.Handle as TcpMessageSocket;
                                    if (tcpMessageSocket != null && tcpMessageSocket.Handle != -1)
                                    {
                                        waitingConnections.Add(waitingConnection);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return waitingConnections;
        }

        /// <summary>
        /// Check if the maximum client channels is reached
        /// </summary>
        /// <returns></returns>
        public bool IsClientChannelsLimitReached()
        {
            if (m_listener != null)
            {
                if (m_listener is TcpTransportListener)
                {
                    TcpTransportListener tcpTransportListener = m_listener as TcpTransportListener;
                    if (tcpTransportListener != null)
                    {
                        return tcpTransportListener.IsClientChannelsLimit;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Get waiting connection for specified server Uri
        /// </summary>
        /// <param name="clientEndpointUri"></param>
        /// <param name="serverUri"></param>
        /// <param name="serverApplicationUri"></param>
        /// <returns></returns>
        public TcpConnectionWaitingEventArgs GetWaitingConnection(Uri clientEndpointUri, Uri serverUri, string serverApplicationUri)
        {
            if (m_listener != null)
            {
                if (m_listener is TcpTransportListener)
                {
                    TcpTransportListener tcpTransportListener = m_listener as TcpTransportListener;
                    if (tcpTransportListener != null)
                    {
                        if (tcpTransportListener.EndpointUrl.Port.Equals(clientEndpointUri.Port))
                        {
                            ConcurrentStack<TcpConnectionWaitingEventArgs> waitingConnections =
                                tcpTransportListener.WaitingConnections.LastOrDefault(x => x.Key == serverUri).Value;
                            foreach (TcpConnectionWaitingEventArgs waitingConnection in waitingConnections)
                            {
                                TcpMessageSocket tcpMessageSocket = waitingConnection.Handle as TcpMessageSocket;
                                if (tcpMessageSocket != null && tcpMessageSocket.Handle != -1)
                                {
                                    // return the first one identified as not expired
                                    return waitingConnection;
                                }
                            }
                        }
                    }
                }
            }

            return null;
        }

        private ITransportListener m_listener;
        private ConnectionWaitingHandlerAsync m_onConnectionWaiting;
        private EventHandler<ConnectionStatusEventArgs> m_onConnectionStatusChanged;
        private readonly ITelemetryContext m_telemetry;
        private readonly ILogger m_logger;

        /// <summary>
        /// the sum of all channels available for channel connections
        /// default: 10 (should be enough for 2 servers)
        /// </summary>
        private uint m_maxClientChannels;

        /// <summary>
        /// the sum of all anonymous connections waiting for a RHE (reverse hello)
        /// default: 2 (should be enough for 2 servers - each should send RHE before opening a new socket)
        /// </summary>
        private uint m_maxAnonymousConnections;

        /// <summary>
        /// a number of waiting connection for every configured server (i.e. RHE already processed)
        /// default (if not configured): 5 per server
        /// </summary>
        private uint m_maxWaitingConnections;

        /// <summary>
        /// Restriction To Single Network Interface flag
        /// default: false
        /// </summary>
        private bool m_restrictToSingleInterface;

        /// <summary>
        /// single network interface IP Address
        /// </summary>
        private string m_singleNetworkInterfaceIPAddress;
    }
}
