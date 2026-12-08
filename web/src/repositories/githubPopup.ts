const channelName = 'quickpr-repository-access'

export function openOnGitHub(url: string) {
  window.open(url, 'quickpr-github', 'noopener,popup,width=1020,height=760')
}

export function announceAccessUpdated() {
  const channel = new BroadcastChannel(channelName)
  channel.postMessage('updated')
  channel.close()
}

export function onAccessUpdated(handle: () => void) {
  const channel = new BroadcastChannel(channelName)
  channel.onmessage = handle
  return () => channel.close()
}
