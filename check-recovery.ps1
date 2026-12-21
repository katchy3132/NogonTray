$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/Recovery.cs"
$policy=[Recovery]::new()
$now=[datetime]::UtcNow
foreach($delay in 5,15,60) {
    if($policy.Schedule($now) -ne $delay){throw 'Wrong retry delay'}
    if($policy.TakeDue($now)){throw 'Early retry'}
    $now=$now.AddSeconds($delay)
    if(!$policy.TakeDue($now) -or $policy.TakeDue($now)){throw 'Expected exactly one retry'}
    $policy.ObserveHealth($true,$now)
}
if($policy.Schedule($now) -ne 0){throw 'Retry limit failed'}
$policy.ObserveHealth($true,$now)
$policy.ObserveHealth($true,$now.AddMinutes(5))
if($policy.Schedule($now.AddMinutes(6)) -ne 5){throw 'Retry budget did not reset'}
$policy.Cancel()
if($policy.TakeDue($now.AddHours(1))){throw 'Cancelled retry ran'}
'Recovery checks passed'
