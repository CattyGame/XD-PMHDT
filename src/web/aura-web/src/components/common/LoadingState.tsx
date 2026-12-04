export default function LoadingState({ children }: { children: string }) {
  return <div className="aura-loading" role="status">
    <span>{children}</span>
    <div aria-hidden="true"><i /><i /></div>
  </div>
}
